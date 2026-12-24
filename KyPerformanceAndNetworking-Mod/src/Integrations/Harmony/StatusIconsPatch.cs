// StatusIconsPatch.cs - Status icons are filled when something changed (SIM-24).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Status icons are filled when something changed (SIM-24). Runs last, so that other mods with the same window
/// come first.</summary>
[HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
internal static class StatusIconsPatch
{
    [HarmonyPriority(Priority.Last)]
    internal static bool Prefix(List<StatusEffect> statusEffects)
    {
        bool run = true;
        try
        {
            run = PanelTurns.MustIcons(statusEffects);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"StatusIconsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(PanelsFeature.Icons, ex);
        }

        if (RuleLog.Due("StatusIconsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StatusIconsPatch", RuleLog.DetailSeconds, $"StatusIconsPatch: returns {run}");
        }

        return run;
    }
}
