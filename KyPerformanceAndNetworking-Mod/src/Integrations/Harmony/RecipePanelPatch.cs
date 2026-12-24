// RecipePanelPatch.cs - The chosen recipe is filled when something changed (SIM-24).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The chosen recipe is filled when something changed (SIM-24). Runs last, so that other mods with the same
/// window come first.</summary>
[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
internal static class RecipePanelPatch
{
    [HarmonyPriority(Priority.Last)]
    internal static bool Prefix(Player player, float ___m_craftTimer, int ___m_selectedVariant,
        bool ___m_touchMultiCrafting)
    {
        bool run = true;
        try
        {
            run = PanelTurns.MustRecipe(player, ___m_craftTimer, ___m_selectedVariant, ___m_touchMultiCrafting);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"RecipePanelPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(PanelsFeature.Recipe, ex);
        }

        if (RuleLog.Due("RecipePanelPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecipePanelPatch", RuleLog.DetailSeconds, $"RecipePanelPatch: returns {run}");
        }

        return run;
    }
}
