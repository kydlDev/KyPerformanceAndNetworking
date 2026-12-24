// WearSpreadPatch.cs - Building pieces are checked evenly over a second instead of in bursts (SIM-02).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Building pieces are checked evenly over a second instead of in bursts (SIM-02).</summary>
[HarmonyPatch(typeof(WearNTearUpdater), "UpdateWearNTear")]
internal static class WearSpreadPatch
{
    internal static bool Prefix(WearNTearUpdater __instance, float deltaTime, float time)
    {
        bool run;
        try
        {
            WearSpread.Run(__instance, deltaTime, time);
            run = !LifecycleRules.IsAttached(BuildingsFeature.Round.State);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"WearSpreadPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(BuildingsFeature.Round, ex);
            run = !LifecycleRules.IsAttached(BuildingsFeature.Round.State);
        }

        if (RuleLog.Due("WearSpreadPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WearSpreadPatch", RuleLog.DetailSeconds, $"WearSpreadPatch: the game's method runs={run}");
        }

        return run;
    }
}
