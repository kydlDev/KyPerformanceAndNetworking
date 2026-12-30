// ChestContentAskedPatch.cs - Who asks a closed chest for its content gets the newest one (FIX-33b).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Who asks a closed chest for its content gets the newest one (FIX-33b).</summary>
[HarmonyPatch(typeof(Container), nameof(Container.GetInventory))]
internal static class ChestContentAskedPatch
{
    internal static void Prefix(Container __instance)
    {
        try
        {
            ClosedChests.Renew(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ChestContentAskedPatch: as in the game - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(ClosedChestsFeature.Closed, ex);
        }

        if (RuleLog.Due("ChestContentAskedPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChestContentAskedPatch", RuleLog.DetailSeconds,
                $"ChestContentAskedPatch: {__instance.name}");
        }
    }
}
