// SmoothFigureStep.cs - Does the game move a figure of others, or the mod, once in every frame? (MOT-02)

// kydl:read-only-observer - it draws figures that other players run; it decides nothing about them.

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Does the game move a figure of others, or the mod, once in every frame (MOT-02)?</summary>
internal static class SmoothFigureStep
{
    internal static bool GameMoves(ZSyncTransform thing, ref bool usedLocalRotation, ZNetView view, Character who)
    {
        bool takes = false;
        try
        {
            takes = MotionFeature.Figures.State is FeatureState.On or FeatureState.Checking &&
                    SmoothFigures.Takes(thing, view, who);

            // the game leaves the turn alone then
            usedLocalRotation = takes;
        }
        catch (Exception ex)
        {
            takes = false;
            ModLog.Warn($"SmoothFigureStep: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MotionFeature.Figures, ex);
        }

        if (RuleLog.Due("SmoothFigureStep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmoothFigureStep", RuleLog.DetailSeconds, $"SmoothFigureStep: returns {!takes}");
        }

        return !takes;
    }
}
