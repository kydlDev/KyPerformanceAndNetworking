// FarLandPatch.cs - The far land is prepared piece by piece and shown in one frame (STR-10).

using System;
using System.Collections;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The far land is prepared piece by piece and shown in one frame (STR-10).</summary>
[HarmonyPatch(typeof(TerrainLod), "RebuildAllHeightmaps")]
internal static class FarLandPatch
{
    internal static bool Prefix(IList ___m_heightmaps, Vector3 ___m_lastPoint)
    {
        bool run = true;
        try
        {
            run = DistantGround.IsPrepared(___m_heightmaps, ___m_lastPoint);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"FarLandPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.FarLand, ex);
        }

        if (RuleLog.Due("FarLandPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarLandPatch", RuleLog.DetailSeconds, $"FarLandPatch: returns {run}");
        }

        return run;
    }
}
