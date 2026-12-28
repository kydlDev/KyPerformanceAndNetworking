// PlantLights.cs - Glowing plants keep their glow but light up nothing around them (OPT-07).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Glowing plants keep their glow but light up nothing around them (OPT-07). A plant is what grows, grows back or
///     is a crop; stands for cores and other things to take keep their light.
/// </summary>
internal static class PlantLights
{
    private const int LookForGoneAt = 512;
    private static readonly List<KeyValuePair<Behaviour, bool>> Changed = new();
    private static int _lookForGoneAt = LookForGoneAt;

    internal static bool IsPlant(Pickable pickable)
    {
        return RuleLog.Decision("PlantLights.IsPlant", pickable.m_harvestable || pickable.m_respawnTimeMinutes > 0f);
    }

    /// <summary>Every plant that is there already, when the setting is switched on in a world.</summary>
    internal static void DarkenAll()
    {
        Restore();
        foreach (Pickable pickable in Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None))
        {
            if (IsPlant(pickable))
            {
                Darken(pickable);
            }
        }

        foreach (Plant plant in Object.FindObjectsByType<Plant>(FindObjectsSortMode.None))
        {
            Darken(plant);
        }

        ModLog.Verbose($"PlantLights.DarkenAll: {Changed.Count} part(s) switched off");
    }

    internal static void Darken(Component plant)
    {
        Light[] lights = plant.GetComponentsInChildren<Light>(true);
        foreach (Light light in lights)
        {
            // it would switch the light on again when the player comes near
            SwitchOff(light.GetComponent<LightLod>());
            SwitchOff(light);
        }

        if (Changed.Count >= _lookForGoneAt)
        {
            Changed.RemoveAll(part => part.Key == null);
            _lookForGoneAt = Mathf.Max(LookForGoneAt, Changed.Count * Units.Twice);
        }

        GameplayFeature.Glow.Counter.Count(lights.Length > 0);
        if (RuleLog.Due("PlantLights.Darken", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlantLights.Darken", RuleLog.DetailSeconds,
                $"PlantLights.Darken: {plant.name}, {lights.Length} light(s)");
        }
    }

    internal static void Restore()
    {
        ModLog.Verbose($"PlantLights.Restore: {Changed.Count} part(s)");
        foreach (KeyValuePair<Behaviour, bool> part in Changed)
        {
            if (part.Key != null)
            {
                part.Key.enabled = part.Value;
            }
        }

        Changed.Clear();
        _lookForGoneAt = LookForGoneAt;
    }

    private static void SwitchOff(Behaviour part)
    {
        if (part != null)
        {
            Changed.Add(new KeyValuePair<Behaviour, bool>(part, part.enabled));
            part.enabled = false;
        }

        if (RuleLog.Due("PlantLights.SwitchOff", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlantLights.SwitchOff", RuleLog.DetailSeconds,
                $"PlantLights.SwitchOff: found={part != null}");
        }
    }
}
