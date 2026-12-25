// FarPlantLights.cs - Glowing plants glow less and light up the ground only near the player (REN-08).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Glowing plants glow less and light up the ground only near the player (REN-08). The game does that for torches
///     and fires, but every thistle and yellow mushroom has a light that never rests: 936 of them took 8 of 27 ms.
/// </summary>
internal static class FarPlantLights
{
    private const float ListSeconds = 4f;
    private const int PerFrame = 100;
    private const double RoundSeconds = 0.15d;

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> All =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly HashSet<ZNetView> Seen = new();
    private static readonly List<GlowingPlant> Plants = new();
    private static readonly TurnPace Pace = new(RoundSeconds, PerFrame);
    private static float _nextList;
    private static int _next;
    private static int _percent;

    /// <summary>How many lights of plants are off now.</summary>
    internal static int Resting => Plants.Sum(plant => plant.Resting);

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (_percent != DrawingSettings.PlantGlowPercent.Value)
        {
            Forget();
            _percent = DrawingSettings.PlantGlowPercent.Value;
        }

        if (camera != null && now >= _nextList)
        {
            _nextList = now + ListSeconds;
            FindNew();
        }

        int turns = Pace.Turns(Plants.Count, Time.unscaledDeltaTime);
        for (int i = 0; camera != null && i < turns; i++)
        {
            _next = _next + 1 < Plants.Count ? _next + 1 : 0;
            Plants[_next].Look(camera.transform.position);
        }

        DrawingFeature.PlantGlow.Counter.Count(Plants.Count > 0);
        if (RuleLog.Due("FarPlantLights.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPlantLights.Round", RuleLog.DetailSeconds, $"FarPlantLights.Round: {Plants.Count} " +
                                                                         $"plant(s), {Resting} off");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FarPlantLights.Forget: {Plants.Count} plant(s) are as in the game again");
        Plants.ForEach(plant => plant.Restore());
        Plants.Clear();
        GlowingPlant.ForgetLooks();
        Seen.Clear();
        _nextList = 0f;
    }

    // every object is asked once
    private static void FindNew()
    {
        Seen.RemoveWhere(thing => thing == null);
        Plants.RemoveAll(plant => plant.IsGone);
        foreach (ZNetView thing in All(ZNetScene.instance).Values)
        {
            if (thing != null && Seen.Add(thing) &&
                (thing.TryGetComponent(out Pickable _) || thing.TryGetComponent(out Plant _)))
            {
                // one that already has the game's own rule for far lights keeps it
                var lights = thing.GetComponentsInChildren<Light>(true)
                    .Where(light => !light.TryGetComponent(out LightLod _)).ToList();
                if (lights.Count > 0)
                {
                    Plants.Add(new GlowingPlant(thing, lights, _percent / 100f));
                }
            }
        }

        if (RuleLog.Due("FarPlantLights.FindNew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPlantLights.FindNew", RuleLog.DetailSeconds, $"FarPlantLights.FindNew: {Seen.Count} " +
                                                                           $"object(s), {Plants.Count} plant(s)");
        }
    }
}
