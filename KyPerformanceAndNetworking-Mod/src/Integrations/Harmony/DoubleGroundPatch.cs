// DoubleGroundPatch.cs - Two records with changes of the same ground become one (STR-12).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Two records with changes of the same ground become one (STR-12).</summary>
[HarmonyPatch(typeof(TerrainComp), "TryCleanInvalidTCs")]
internal static class DoubleGroundPatch
{
    internal static bool Prefix(TerrainComp __instance, HashSet<TerrainComp> ___s_duplicateInstances,
        List<TerrainComp> ___s_instances)
    {
        // after an error the game must not delete anything either: both records stay until the next start
        const bool GameRuns = false;
        try
        {
            if (___s_duplicateInstances.Count > 0)
            {
                GroundRecords.Join(__instance, ___s_duplicateInstances, ___s_instances);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"DoubleGroundPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Edits, ex);
        }

        ModLog.Verbose($"DoubleGroundPatch: {___s_duplicateInstances.Count} left, returns {GameRuns}");
        return GameRuns;
    }
}
