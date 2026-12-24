// GroundShapePatch.cs - Ground is only built again when its heights changed (STR-09).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Ground is only built again when its heights changed (STR-09).</summary>
[HarmonyPatch(typeof(Heightmap), "RebuildCollisionMesh")]
internal static class GroundShapePatch
{
    internal static bool Prefix(Heightmap __instance, List<float> ___m_heights, Mesh ___m_collisionMesh)
    {
        bool run = true;
        try
        {
            run = GroundShapes.MustShape(__instance, ___m_heights, ___m_collisionMesh);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"GroundShapePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Shapes, ex);
        }

        if (RuleLog.Due("GroundShapePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundShapePatch", RuleLog.DetailSeconds, $"GroundShapePatch: returns {run}");
        }

        return run;
    }
}
