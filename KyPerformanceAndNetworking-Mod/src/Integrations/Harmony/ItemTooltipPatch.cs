// ItemTooltipPatch.cs - The text of an item is made when something changed (SIM-24).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The text of an item is made when something changed (SIM-24). Runs last, so that other mods with the same
/// window come first.</summary>
[HarmonyPatch(typeof(InventoryGrid), "CreateItemTooltip")]
internal static class ItemTooltipPatch
{
    [HarmonyPriority(Priority.Last)]
    internal static bool Prefix(ItemDrop.ItemData item, UITooltip tooltip)
    {
        bool run = true;
        try
        {
            run = PanelTurns.MustTooltip(item, tooltip);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"ItemTooltipPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(PanelsFeature.Tooltip, ex);
        }

        if (RuleLog.Due("ItemTooltipPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ItemTooltipPatch", RuleLog.DetailSeconds, $"ItemTooltipPatch: returns {run}");
        }

        return run;
    }
}
