// DepositPartPatch.cs - A deposit that lost several parts in a frame gets its new shape once (EXT-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A deposit that lost several parts in a frame gets its new shape once (EXT-01).</summary>
[HarmonyPatch(typeof(MineRock5), "RPC_SetAreaHealth")]
internal static class DepositPartPatch
{
    internal static bool Prefix(MineRock5 __instance, int index, float health)
    {
        bool run = false;
        try
        {
            DepositShapes.PartChanged(__instance, index, health);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"DepositPartPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MiningFeature.Shapes, ex);
        }

        if (RuleLog.Due("DepositPartPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositPartPatch", RuleLog.DetailSeconds, $"DepositPartPatch: part {index}, returns {run}");
        }

        return run;
    }
}
