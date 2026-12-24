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
    internal static bool Prefix(ZNetScene __instance, Vector2s sector, ref bool __result, out bool __state)
    {
        bool run;
        __state = true;
        try
        {
            __state = ZoneUse.HasObjects(__instance, sector);
            __result = __state;
            run = CheckMode.GameRunsToo(LoadingFeature.Lookup);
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

    // "still in use" may be a second old and only keeps the zone longer; "empty" must be the game's answer too
    internal static void Postfix(Vector2s sector, bool __result, bool __state, bool __runOriginal)
    {
        bool compare = CheckMode.CanCompare(LoadingFeature.Lookup, __runOriginal);
        if (compare)
        {
            LoadingFeature.Lookup.Compare(__state || !__result,
                $"zone {sector.x}/{sector.y}, ours in use={__state}, game={__result}");
        }

        if (RuleLog.Due("ZoneUsePatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneUsePatch.Postfix", RuleLog.DetailSeconds, $"ZoneUsePatch.Postfix: {compare}");
        }
    }
}
