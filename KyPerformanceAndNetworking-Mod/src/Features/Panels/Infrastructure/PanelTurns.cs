// PanelTurns.cs - Which window of the game must be filled in this frame? (SIM-24)

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Panels.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Panels.Infrastructure;

/// <summary>Which window of the game must be filled in this frame (SIM-24)?</summary>
internal static class PanelTurns
{
    private static readonly PanelPace Build = new();
    private static readonly PanelPace Crosshair = new();
    private static readonly PanelPace Icons = new();
    private static readonly PanelPace RecipePanel = new();
    private static readonly PanelPace Tooltip = new();

    /// <summary>The chosen piece and what it costs. In every frame while the menu with all pieces is open.</summary>
    internal static bool MustBuild(Player player, bool all, bool menuOpen, Piece hovered)
    {
        int key = PanelPace.Mix(Number(hovered), player.InPlaceMode());
        if (player.InPlaceMode())
        {
            player.GetBuildSelection(out Piece piece, out Vector2Int place, out int _, out Piece.PieceCategory page,
                out PieceTable _);
            key = PanelPace.Mix(PanelPace.Mix(PanelPace.Mix(key, Number(piece)), place.GetHashCode()), (int)page);
        }

        bool must = Build.Due(key, Time.unscaledTime) || all || menuOpen;
        PanelsFeature.Build.Counter.Count(must);
        if (RuleLog.Due("PanelTurns.MustBuild", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PanelTurns.MustBuild", RuleLog.DetailSeconds, $"PanelTurns.MustBuild: menu={menuOpen}, " +
                                                                         $"returns {must}");
        }

        return must;
    }

    /// <summary>Name and keys of what you look at. In every frame while a bow is drawn.</summary>
    internal static bool MustCrosshair(Player player, float bow)
    {
        int key = PanelPace.Mix(Number(player.GetHoverObject()), Number(player.GetHoveringPiece()));
        key = PanelPace.Mix(PanelPace.Mix(key, bow > 0f), ZInput.IsGamepadActive());
        key = PanelPace.Mix(PanelPace.Mix(key, player.IsAttached()), TextViewer.instance.IsVisible());
        bool must = Crosshair.Due(key, Time.unscaledTime) || bow > 0f;
        PanelsFeature.Crosshair.Counter.Count(must);
        if (RuleLog.Due("PanelTurns.MustCrosshair", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PanelTurns.MustCrosshair", RuleLog.DetailSeconds, $"PanelTurns.MustCrosshair: " +
                                                                             $"bow={bow:0.0}, returns {must}");
        }

        return must;
    }

    /// <summary>The icons of rested, wet, poisoned and so on.</summary>
    internal static bool MustIcons(List<StatusEffect> effects)
    {
        int key = effects.Count;
        foreach (StatusEffect effect in effects)
        {
            key = PanelPace.Mix(PanelPace.Mix(key, effect.GetInstanceID()), effect.m_isNew);
        }

        bool must = Icons.Due(key, Time.unscaledTime);
        PanelsFeature.Icons.Counter.Count(must);
        if (RuleLog.Due("PanelTurns.MustIcons", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PanelTurns.MustIcons", RuleLog.DetailSeconds, $"PanelTurns.MustIcons: {effects.Count} " +
                                                                         $"effect(s), returns {must}");
        }

        return must;
    }

    /// <summary>The chosen recipe. In every frame while something is being made.</summary>
    internal static bool MustRecipe(Player player, float craftTimer, int variant, bool touchMany)
    {
        bool many = touchMany || ZInput.GetButton("AltPlace") || ZInput.GetButton("JoyLStick");
        int key = PanelPace.Mix(PanelPace.Mix(Number(player.GetCurrentCraftingStation()), variant), many);
        bool must = RecipePanel.Due(PanelPace.Mix(key, craftTimer < 0f), Time.unscaledTime) || craftTimer >= 0f;
        PanelsFeature.Recipe.Counter.Count(must);
        if (RuleLog.Due("PanelTurns.MustRecipe", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PanelTurns.MustRecipe", RuleLog.DetailSeconds, $"PanelTurns.MustRecipe: " +
                                                                          $"timer={craftTimer:0.0}, returns {must}");
        }

        return must;
    }

    /// <summary>Another recipe was chosen, or the list was made again.</summary>
    internal static void RecipeChosen()
    {
        RecipePanel.Void();

        if (RuleLog.Due("PanelTurns.RecipeChosen", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PanelTurns.RecipeChosen", RuleLog.DetailSeconds, $"PanelTurns.RecipeChosen: due again at " +
                                                                            $"{Time.unscaledTime:0.0}s");
        }
    }

    /// <summary>The long text of the item under the mouse.</summary>
    internal static bool MustTooltip(ItemDrop.ItemData item, UITooltip tooltip)
    {
        int key = PanelPace.Mix(PanelPace.Mix(item.GetHashCode(), Number(tooltip)), item.m_stack);
        key = PanelPace.Mix(PanelPace.Mix(key, item.m_quality), item.m_equipped);
        // a slot that was empty in between has lost its text
        bool must = Tooltip.Due(PanelPace.Mix(key, string.IsNullOrEmpty(tooltip.m_text)), Time.unscaledTime);
        PanelsFeature.Tooltip.Counter.Count(must);
        if (RuleLog.Due("PanelTurns.MustTooltip", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PanelTurns.MustTooltip", RuleLog.DetailSeconds, $"PanelTurns.MustTooltip: " +
                                                                           $"{item.m_shared.m_name}, returns {must}");
        }

        return must;
    }

    private static int Number(Object thing)
    {
        return RuleLog.Decision("PanelTurns.Number", thing == null ? 0 : thing.GetInstanceID());
    }
}
