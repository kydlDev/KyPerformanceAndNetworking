// HarvestPatch.cs - Is it this PC's player who picks the crop? (OPT-05)

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Is it this PC's player who picks the crop? (OPT-05)</summary>
[HarmonyPatch(typeof(Pickable), "RPC_Pick")]
internal static class HarvestPatch
{
    internal static void Prefix(Pickable __instance, long sender)
    {
        try
        {
            CropPickup.Begin(__instance, sender);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"HarvestPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Harvest, ex);
        }
    }

    // also after an error in the game's method
    internal static void Finalizer()
    {
        CropPickup.Forget();

        if (RuleLog.Due("HarvestPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HarvestPatch.Finalizer", RuleLog.DetailSeconds, $"HarvestPatch.Finalizer: at " +
                                                                           $"{Time.unscaledTime:0.0}s");
        }
    }
}
