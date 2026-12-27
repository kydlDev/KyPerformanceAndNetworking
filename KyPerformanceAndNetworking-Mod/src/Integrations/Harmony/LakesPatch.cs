// LakesPatch.cs - The lakes of a world are found without a root for every pair of points (STR-20).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The lakes of a world are found without a root for every pair of points (STR-20).</summary>
[HarmonyPatch(typeof(WorldGenerator), "MergePoints")]
internal static class LakesPatch
{
    internal static bool Prefix(WorldGenerator __instance, List<Vector2> points, float range,
        ref List<Vector2> __result)
    {
        bool run = true;
        try
        {
            if (RiverSearch.TryMerge(__instance, points, range, out List<Vector2> merged))
            {
                __result = merged;
                run = false;
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"LakesPatch: the game looks itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.WorldMap, ex);
        }

        ModLog.Verbose($"LakesPatch: returns {run}");
        return run;
    }
}
