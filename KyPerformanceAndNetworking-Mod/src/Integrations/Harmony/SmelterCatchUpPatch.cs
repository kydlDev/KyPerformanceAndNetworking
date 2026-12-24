// SmelterCatchUpPatch.cs - A smelter that was out of reach makes up for the time in one go (SIM-17).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A smelter that was out of reach makes up for the time in one go (SIM-17).</summary>
[HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
internal static class SmelterCatchUpPatch
{
    internal static bool Prefix(Smelter __instance)
    {
        bool run;
        try
        {
            run = !SmelterCatchUp.TryRun(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SmelterCatchUpPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(StationsFeature.CatchUp, ex);
            run = !LifecycleRules.IsAttached(StationsFeature.CatchUp.State);
        }

        if (RuleLog.Due("SmelterCatchUpPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmelterCatchUpPatch", RuleLog.DetailSeconds, $"SmelterCatchUpPatch: the game's method " +
                                                                        $"runs={run}");
        }

        return run;
    }
}
