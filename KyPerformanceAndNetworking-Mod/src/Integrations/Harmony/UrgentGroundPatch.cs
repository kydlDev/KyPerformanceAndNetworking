// UrgentGroundPatch.cs - Ground the game needs right now is built at once instead of waiting in the queue (STR-08).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Ground the game needs right now is built at once instead of waiting in the queue (STR-08).</summary>
[HarmonyPatch(typeof(HeightmapBuilder), "RequestTerrainSync")]
internal static class UrgentGroundPatch
{
    internal static bool Prefix(HeightmapBuilder __instance, Vector3 center, int width, float scale,
        bool distantLod, WorldGenerator worldGen, ref HeightmapBuilder.HMBuildData __result)
    {
        bool run;
        try
        {
            HeightmapBuilder.HMBuildData built = UrgentGround.TryBuild(__instance,
                new HeightmapBuilder.HMBuildData(center, width, scale, distantLod, worldGen));
            run = built == null;
            __result = built;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"UrgentGroundPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Ground, ex);
            run = !LifecycleRules.IsAttached(LoadingFeature.Ground.State);
        }

        if (RuleLog.Due("UrgentGroundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UrgentGroundPatch", RuleLog.DetailSeconds, $"UrgentGroundPatch: the game's method " +
                                                                      $"runs={run}");
        }

        return run;
    }
}
