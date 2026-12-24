// DepositLookPatch.cs - A deposit looks once per frame what still holds (EXT-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A deposit looks once per frame what still holds (EXT-01).</summary>
[HarmonyPatch(typeof(MineRock5), "CheckSupport")]
internal static class DepositLookPatch
{
    internal static bool Prefix(MineRock5 __instance)
    {
        bool run = DepositFalls.Looking;
        try
        {
            if (!run)
            {
                DepositFalls.Ask(__instance);
            }
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"DepositLookPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MiningFeature.Falls, ex);
        }

        if (RuleLog.Due("DepositLookPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositLookPatch", RuleLog.DetailSeconds, $"DepositLookPatch: returns {run}");
        }

        return run;
    }
}
