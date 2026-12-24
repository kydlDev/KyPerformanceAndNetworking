// LateActionPatch.cs - Blows and jumps of others are shown where they happened (MOT-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Blows and jumps of others are shown where they happened (MOT-07).</summary>
[HarmonyPatch(typeof(ZSyncAnimation), "RPC_SetTrigger")]
internal static class LateActionPatch
{
    internal static bool Prefix(ZSyncAnimation __instance, string name, Animator ___m_animator)
    {
        bool run = true;
        try
        {
            run = !SmoothFigures.TryLater(__instance, ___m_animator, name);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"LateActionPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MotionFeature.Figures, ex);
        }

        if (RuleLog.Due("LateActionPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LateActionPatch", RuleLog.DetailSeconds, $"LateActionPatch: {name}, returns {run}");
        }

        return run;
    }
}
