// DepositBreakPatch.cs - A deposit that nothing holds falls over several frames (EXT-01, CRW-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A deposit that nothing holds falls over several frames (EXT-01, CRW-07).</summary>
[HarmonyPatch(typeof(MineRock5), "DamageArea")]
internal static class DepositBreakPatch
{
    internal static bool Prefix(MineRock5 __instance, int hitAreaIndex, HitData hit, ref bool __result)
    {
        bool run = !DepositFalls.Looking && !DepositFalls.TooMany();
        try
        {
            if (!run)
            {
                __result = false;
                DepositFalls.Falls(__instance, hitAreaIndex, hit);
            }
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"DepositBreakPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MiningFeature.Falls, ex);
        }

        if (RuleLog.Due("DepositBreakPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositBreakPatch", RuleLog.DetailSeconds, $"DepositBreakPatch: part {hitAreaIndex}, " +
                $"returns {run}");
        }

        return run;
    }
}
