// ZonesAroundPatch.cs - Zones around the player are made from the inside out (STR-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Zones around the player are made from the inside out (STR-07).</summary>
[HarmonyPatch(typeof(ZoneSystem), "CreateLocalZones")]
internal static class ZonesAroundPatch
{
    internal static bool Prefix(ZoneSystem __instance, Vector3 refPoint, ref bool __result)
    {
        bool run;
        try
        {
            __result = ZonesAround.Make(__instance, refPoint);
            run = !LifecycleRules.IsAttached(LoadingFeature.Zones.State);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ZonesAroundPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Zones, ex);
            run = !LifecycleRules.IsAttached(LoadingFeature.Zones.State);
        }

        if (RuleLog.Due("ZonesAroundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZonesAroundPatch", RuleLog.DetailSeconds, $"ZonesAroundPatch: the game's method runs={run}");
        }

        return run;
    }
}
