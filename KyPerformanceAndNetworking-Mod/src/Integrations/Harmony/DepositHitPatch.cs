// DepositHitPatch.cs - A swing with the key held mines the whole deposit (EXT-02).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A swing with the key held mines the whole deposit (EXT-02).</summary>
[HarmonyPatch(typeof(MineRock5), nameof(MineRock5.Damage))]
internal static class DepositHitPatch
{
    internal static void Prefix(MineRock5 __instance, HitData hit)
    {
        try
        {
            WholeDeposit.Seen(__instance, hit);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"DepositHitPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Deposit, ex);
        }

        if (RuleLog.Due("DepositHitPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositHitPatch", RuleLog.DetailSeconds, $"DepositHitPatch: " +
                $"breaking={WholeDeposit.Breaking}");
        }
    }
}
