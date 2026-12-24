// CrosshairPatch.cs - The text under the crosshair is made when something changed (SIM-24).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The text under the crosshair is made when something changed (SIM-24). Runs last, so that other mods with
/// the same window come first.</summary>
[HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
internal static class CrosshairPatch
{
    [HarmonyPriority(Priority.Last)]
    internal static bool Prefix(Player player, float bowDrawPercentage)
    {
        bool run = true;
        try
        {
            run = PanelTurns.MustCrosshair(player, bowDrawPercentage);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"CrosshairPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(PanelsFeature.Crosshair, ex);
        }

        if (RuleLog.Due("CrosshairPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrosshairPatch", RuleLog.DetailSeconds, $"CrosshairPatch: returns {run}");
        }

        return run;
    }
}
