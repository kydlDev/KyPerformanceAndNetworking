// StationLinePatch.cs - The line from a workbench extension keeps one timer (FIX-32).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The line from a workbench extension keeps one timer (FIX-32).</summary>
[HarmonyPatch(typeof(StationExtension), nameof(StationExtension.StartConnectionEffect), typeof(Vector3), typeof(float))]
internal static class StationLinePatch
{
    internal static bool Prefix(StationExtension __instance, Vector3 targetPos, float timeout,
        GameObject ___m_connection)
    {
        bool run = true;
        try
        {
            run = StationLines.Must(__instance, targetPos, timeout, ___m_connection);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"StationLinePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(FixesFeature.Lines, ex);
        }

        if (RuleLog.Due("StationLinePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StationLinePatch", RuleLog.DetailSeconds, $"StationLinePatch: returns {run}");
        }

        return run;
    }
}
