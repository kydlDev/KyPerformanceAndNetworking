// SnapPointsPatch.cs - Every near piece gives its snap points once (SIM-24).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Every near piece gives its snap points once (SIM-24). Runs last, so that other mods with the same window
/// come first.</summary>
[HarmonyPatch(typeof(Piece), nameof(Piece.GetSnapPoints), typeof(Vector3), typeof(float),
    typeof(List<Transform>), typeof(List<Piece>))]
internal static class SnapPointsPatch
{
    [HarmonyPriority(Priority.Last)]
    internal static bool Prefix(Vector3 point, float radius, List<Transform> points, List<Piece> pieces,
        Collider[] ___s_pieceColliders, int ___s_pieceRayMask)
    {
        bool run = true;
        try
        {
            run = !SnapPoints.TryFill(point, radius, points, pieces, ___s_pieceColliders, ___s_pieceRayMask);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"SnapPointsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(PanelsFeature.Snapping, ex);
        }

        if (RuleLog.Due("SnapPointsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SnapPointsPatch", RuleLog.DetailSeconds, $"SnapPointsPatch: returns {run}");
        }

        return run;
    }
}
