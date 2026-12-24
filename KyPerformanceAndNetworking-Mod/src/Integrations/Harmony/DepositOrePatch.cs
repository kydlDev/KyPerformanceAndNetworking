// DepositOrePatch.cs - The ore of a deposit that is mined as a whole comes in stacks (EXT-02).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The ore of a deposit that is mined as a whole comes in stacks (EXT-02).</summary>
[HarmonyPatch(typeof(DropTable), nameof(DropTable.GetDropList), new Type[0])]
internal static class DepositOrePatch
{
    internal static void Postfix(ref List<GameObject> __result)
    {
        try
        {
            __result = WholeDeposit.Breaking ? OrePile.Take(__result) : __result;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"DepositOrePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Deposit, ex);
        }

        if (RuleLog.Due("DepositOrePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositOrePatch", RuleLog.DetailSeconds, $"DepositOrePatch: " +
                $"breaking={WholeDeposit.Breaking}");
        }
    }
}
