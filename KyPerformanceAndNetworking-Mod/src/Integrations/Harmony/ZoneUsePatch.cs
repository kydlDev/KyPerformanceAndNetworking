// ZoneUsePatch.cs - One walk over the scene tells for all zones whether they are still in use (STR-05).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>One walk over the scene tells for all zones whether they are still in use (STR-05).</summary>
[HarmonyPatch(typeof(ZNetScene), "HaveInstanceInSector")]
internal static class ZoneUsePatch
{
    internal static bool Prefix(ZNetScene __instance, Vector2s sector, ref bool __result)
    {
        bool run;
        try
        {
            __result = ZoneUse.HasObjects(__instance, sector);
            run = !LifecycleRules.IsAttached(LoadingFeature.Lookup.State);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ZoneUsePatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Lookup, ex);
            run = !LifecycleRules.IsAttached(LoadingFeature.Lookup.State);
        }

        if (RuleLog.Due("ZoneUsePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneUsePatch", RuleLog.DetailSeconds, $"ZoneUsePatch: the game's method runs={run}");
        }

        return run;
    }
}
