// SmoothFigurePatch.cs - Figures of others are moved by the mod, once in every frame (MOT-02).

// kydl:read-only-observer - it draws figures that other players run; it decides nothing about them.

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Figures of others are moved by the mod, once in every frame (MOT-02).</summary>
[HarmonyPatch(typeof(ZSyncTransform), "SyncPosition")]
internal static class SmoothFigurePatch
{
    internal static bool Prefix(ZSyncTransform __instance, ref bool usedLocalRotation, ZNetView ___m_nview,
        Character ___m_character)
    {
        bool takes = false;
        try
        {
            takes = SmoothFigures.Takes(__instance, ___m_nview, ___m_character);

            // the game leaves the turn alone then
            usedLocalRotation = takes;
        }
        catch (Exception ex)
        {
            takes = false;
            ModLog.Warn($"SmoothFigurePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MotionFeature.Figures, ex);
        }

        if (RuleLog.Due("SmoothFigurePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmoothFigurePatch", RuleLog.DetailSeconds, $"SmoothFigurePatch: returns {!takes}");
        }

        return !takes;
    }
}
