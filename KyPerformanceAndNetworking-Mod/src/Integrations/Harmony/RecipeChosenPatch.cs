// RecipeChosenPatch.cs - Another recipe was chosen: its window is filled at once (SIM-24).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Another recipe was chosen: its window is filled at once (SIM-24).</summary>
[HarmonyPatch(typeof(InventoryGui), "SetRecipe")]
internal static class RecipeChosenPatch
{
    internal static void Postfix() => PanelTurns.RecipeChosen();
}
