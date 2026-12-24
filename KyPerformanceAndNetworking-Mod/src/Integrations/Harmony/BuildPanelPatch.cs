// BuildPanelPatch.cs - The window of the chosen piece is filled when something changed (SIM-24).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The window of the chosen piece is filled when something changed (SIM-24). Runs last, so that other mods
/// with the same window come first.</summary>
[HarmonyPatch(typeof(Hud), "UpdateBuild")]
internal static class BuildPanelPatch
{
    [HarmonyPriority(Priority.Last)]
    internal static bool Prefix(Player player, bool forceUpdateAllBuildStatuses, BuildUi ___m_buildUi,
        Piece ___m_hoveredPiece)
    {
        bool run = true;
        try
        {
            run = PanelTurns.MustBuild(player, forceUpdateAllBuildStatuses, ___m_buildUi.gameObject.activeSelf,
                ___m_hoveredPiece);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"BuildPanelPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(PanelsFeature.Build, ex);
        }

        if (RuleLog.Due("BuildPanelPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildPanelPatch", RuleLog.DetailSeconds, $"BuildPanelPatch: returns {run}");
        }

        return run;
    }
}
