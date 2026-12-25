// FarPlantLights.cs - Glowing plants light up the ground only near the player (REN-08).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Glowing plants light up the ground only near the player (REN-08). The game does that for torches and fires, but
///     every thistle and yellow mushroom has a light that never rests. In the user's farm 936 of them took 8 of 27 ms.
/// </summary>
internal static class FarPlantLights
{
    private const float ListSeconds = 4f;
    private const int PerFrame = 100;

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> All =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly HashSet<ZNetView> Seen = new();
    private static readonly List<PlantLight> Lights = new();
    private static float _nextList;
    private static int _next;

    /// <summary>How many lights of plants are off now.</summary>
    internal static int Resting => Lights.Count(light => light.IsOff);

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _nextList)
        {
            _nextList = now + ListSeconds;
            FindNew();
        }

        for (int i = 0; camera != null && i < Mathf.Min(PerFrame, Lights.Count); i++)
        {
            _next = _next + 1 < Lights.Count ? _next + 1 : 0;
            Lights[_next].Look(camera.transform.position);
        }

        DrawingFeature.PlantGlow.Counter.Count(Lights.Count > 0);
        if (RuleLog.Due("FarPlantLights.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPlantLights.Round", RuleLog.DetailSeconds, $"FarPlantLights.Round: {Lights.Count} " +
                                                                         $"light(s), {Resting} off");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FarPlantLights.Forget: {Lights.Count} light(s) are as in the game again");
        Lights.ForEach(light => light.Restore());
        Lights.Clear();
        Seen.Clear();
        _nextList = 0f;
    }

    // every object is asked once
    private static void FindNew()
    {
        Seen.RemoveWhere(thing => thing == null);
        Lights.RemoveAll(light => light.IsGone);
        foreach (ZNetView thing in All(ZNetScene.instance).Values)
        {
            if (thing != null && Seen.Add(thing) &&
                (thing.TryGetComponent(out Pickable _) || thing.TryGetComponent(out Plant _)))
            {
                // one that already has the game's own rule for far lights keeps it
                Lights.AddRange(thing.GetComponentsInChildren<Light>(true)
                    .Where(light => !light.TryGetComponent(out LightLod _)).Select(light => new PlantLight(light)));
            }
        }

        if (RuleLog.Due("FarPlantLights.FindNew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPlantLights.FindNew", RuleLog.DetailSeconds, $"FarPlantLights.FindNew: {Seen.Count} " +
                                                                           $"object(s), {Lights.Count} light(s)");
        }
    }

    /// <summary>The light of one plant and how bright the game made it.</summary>
    private sealed class PlantLight
    {
        private readonly float _bright;
        private readonly Light _light;

        internal PlantLight(Light light)
        {
            _light = light;
            _bright = light.intensity;
            RuleLog.Verbose($"FarPlantLights.PlantLight: {light.name}, {_bright:0.0} bright");
        }

        internal bool IsGone => _light == null;

        internal bool IsOff { get; private set; }

        internal void Look(Vector3 eye)
        {
            bool here = _light != null;
            float share = here ? PlantLightReach.Share(Vector3.Distance(_light.transform.position, eye)) : 0f;
            if (here && share <= 0f && _light.enabled)
            {
                _light.enabled = false;
                IsOff = true;
            }
            else if (here && share > 0f)
            {
                // only what was switched off here comes back
                _light.enabled |= IsOff;
                IsOff = false;
                _light.intensity = _bright * share;
            }
            else
            {
                // as it should be
            }

            if (RuleLog.Due("FarPlantLights.Look", RuleLog.DetailSeconds))
            {
                RuleLog.Every("FarPlantLights.Look", RuleLog.DetailSeconds, $"FarPlantLights.Look: here={here}, " +
                                                                            $"share={share:0.0}");
            }
        }

        internal void Restore()
        {
            if (_light != null)
            {
                _light.enabled |= IsOff;
                _light.intensity = _bright;
            }

            IsOff = false;
            if (RuleLog.Due("FarPlantLights.Restore", RuleLog.DetailSeconds))
            {
                RuleLog.Every("FarPlantLights.Restore", RuleLog.DetailSeconds, $"FarPlantLights.Restore: " +
                                                                               $"{_bright:0.0} bright");
            }
        }
    }
}
