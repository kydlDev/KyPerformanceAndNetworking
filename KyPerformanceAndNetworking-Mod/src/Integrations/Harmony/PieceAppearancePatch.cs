// PieceAppearancePatch.cs - The look of a piece is only set when its health or snow changed (SIM-04).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The look of a piece is only set when its health or snow changed (SIM-04).</summary>
[HarmonyPatch(typeof(WearNTear), "UpdateVisual")]
internal static class PieceAppearancePatch
{
    private static readonly LookMemory Shown = new();

    internal static void Forget()
    {
        ModLog.Verbose($"PieceAppearancePatch.Forget: {Shown.Count} piece(s)");
        Shown.Clear();
    }

    /// <summary>The piece is gone; its number never comes back.</summary>
    internal static void Gone(WearNTear piece)
    {
        Shown.Drop(piece.GetInstanceID());
        if (RuleLog.Due("PieceAppearancePatch.Gone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceAppearancePatch.Gone", RuleLog.DetailSeconds, $"PieceAppearancePatch.Gone: " +
                                                                              $"{Shown.Count} left");
        }
    }

    internal static bool Prefix(WearNTear __instance, float ___m_healthPercentage)
    {
        bool run;
        try
        {
            run = Shown.IsNew(__instance.GetInstanceID(), ___m_healthPercentage, __instance.m_snowBuildup);
            BuildingsFeature.Appearance.Counter.Count(run);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PieceAppearancePatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(BuildingsFeature.Appearance, ex);
            run = !LifecycleRules.IsAttached(BuildingsFeature.Appearance.State);
        }

        if (RuleLog.Due("PieceAppearancePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceAppearancePatch", RuleLog.DetailSeconds, $"PieceAppearancePatch: the game's method " +
                                                                         $"runs={run}");
        }

        return run;
    }
}
