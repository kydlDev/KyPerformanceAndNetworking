// GrassTurnsPatch.cs - Grass grows again by time, the nearest first (REN-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using System.Collections;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Grass grows again by time, the nearest first (REN-10).</summary>
[HarmonyPatch(typeof(ClutterSystem), "GeneratePatches")]
internal static class GrassTurnsPatch
{
    internal static bool Prefix(ClutterSystem __instance, Vector3 center, IDictionary ___m_patches)
    {
        bool run = true;
        try
        {
            run = !GrassTurns.TryTurns(__instance, ___m_patches, center);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"GrassTurnsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.Grass, ex);
        }

        if (RuleLog.Due("GrassTurnsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GrassTurnsPatch", RuleLog.DetailSeconds, $"GrassTurnsPatch: returns {run}");
        }

        return run;
    }
}
