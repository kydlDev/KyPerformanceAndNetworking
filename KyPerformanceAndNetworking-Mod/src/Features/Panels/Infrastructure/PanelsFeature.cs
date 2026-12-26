// PanelsFeature.cs - Windows and build mode of the game cost less (SIM-24).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Panels.Infrastructure;

/// <summary>Windows and build mode of the game cost less (SIM-24).</summary>
internal sealed class PanelsFeature : IFeature
{
    internal const string FeatureId = "panels";
    private readonly FeatureGroup _group;

    internal PanelsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterMenus, Build, Crosshair, Icons, Recipe, Tooltip,
            Snapping, Fog);
        ModLog.Verbose($"PanelsFeature: made, id={Id}");
    }

    /// <summary>SIM-24: the window of the chosen piece.</summary>
    internal static FeatureUnit Build { get; } = FeatureUnits.Make("SIM-24a", () => { },
        new HarmonyPatchPart("SIM-24a", typeof(BuildPanelPatch), "the build window is filled in every frame",
            "Hud.UpdateBuild"));

    /// <summary>SIM-24: the text under the crosshair.</summary>
    internal static FeatureUnit Crosshair { get; } = FeatureUnits.Make("SIM-24b", () => { },
        new HarmonyPatchPart("SIM-24b", typeof(CrosshairPatch), "its text is made in every frame",
            "Hud.UpdateCrosshair"));

    /// <summary>SIM-24: status icons.</summary>
    internal static FeatureUnit Icons { get; } = FeatureUnits.Make("SIM-24c", () => { },
        new HarmonyPatchPart("SIM-24c", typeof(StatusIconsPatch), "status icons are filled in every frame",
            "Hud.UpdateStatusEffects"));

    /// <summary>SIM-24: the chosen recipe.</summary>
    internal static FeatureUnit Recipe { get; } = FeatureUnits.Make("SIM-24d", () => { },
        new HarmonyPatchPart("SIM-24d", typeof(RecipePanelPatch), "the recipe is filled in every frame",
            "InventoryGui.UpdateRecipe"),
        new HarmonyPatchPart("SIM-24d", typeof(RecipeChosenPatch), "the recipe is filled in every frame",
            "InventoryGui.SetRecipe"));

    /// <summary>SIM-24: the text of the item under the mouse.</summary>
    internal static FeatureUnit Tooltip { get; } = FeatureUnits.Make("SIM-24e", () => { },
        new HarmonyPatchPart("SIM-24e", typeof(ItemTooltipPatch), "item texts are made in every frame",
            "InventoryGrid.CreateItemTooltip"));

    /// <summary>SIM-24: snap points of near pieces.</summary>
    internal static FeatureUnit Snapping { get; } = FeatureUnits.Make("SIM-24f", SnapPoints.Forget,
        new HarmonyPatchPart("SIM-24f", typeof(SnapPointsPatch), "snap points are searched per collider",
            "Piece.GetSnapPoints"));

    /// <summary>REN-30: the fog on the map.</summary>
    internal static FeatureUnit Fog { get; } = FeatureUnits.Make("REN-30", MapFog.Forget,
        new HarmonyPatchPart("REN-30", typeof(MapFogPatch), "exploring sends the whole map to the graphics card",
            "Minimap.Explore"),
        new HarmonyPatchPart("REN-30", typeof(MapPointPatch), "exploring sends the whole map to the graphics card",
            "Minimap.Explore"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("PanelsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("PanelsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("PanelsFeature.Stop", _group.Stop());
    }
}
