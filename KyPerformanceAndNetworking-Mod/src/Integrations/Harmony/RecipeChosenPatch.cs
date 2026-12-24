// RecipeChosenPatch.cs - Another recipe was chosen: its window is filled at once (SIM-24).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Another recipe was chosen: its window is filled at once (SIM-24).</summary>
[HarmonyPatch(typeof(InventoryGui), "SetRecipe")]
internal static class RecipeChosenPatch
{
    internal static void Postfix()
    {
        PanelTurns.RecipeChosen();

        if (RuleLog.Due("RecipeChosenPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecipeChosenPatch.Postfix", RuleLog.DetailSeconds, $"RecipeChosenPatch.Postfix: at " +
                                                                              $"{Time.unscaledTime:0.0}s");
        }
    }
}
