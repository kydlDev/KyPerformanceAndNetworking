// SpawnExpectedPatch.cs - A creature that appears in a moment counts as being there already (EXT-05).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A creature that appears in a moment counts as being there already (EXT-05).</summary>
[HarmonyPatch(typeof(SpawnSystem), "HaveInstanceInRange")]
internal static class SpawnExpectedPatch
{
    internal static void Postfix(GameObject prefab, Vector3 centerPoint, float minDistance, ref bool __result)
    {
        try
        {
            __result = __result || SpawnTurns.Expects(prefab, centerPoint, minDistance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SpawnExpectedPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Turns, ex);
        }

        ModLog.Verbose($"SpawnExpectedPatch: {prefab.name}, returns {__result}");
    }
}
