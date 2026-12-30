// WindowTestHooks.cs - the DrakesTestLab hooks that read what the windows of the game show.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks that read what the windows of the game show (SIM-24).</summary>
internal static class WindowTestHooks
{
    private static readonly AccessTools.FieldRef<Hud, List<RectTransform>> IconList =
        AccessTools.FieldRefAccess<Hud, List<RectTransform>>("m_statusEffects");

    private static readonly Dictionary<string, string> Before = new();

    /// What a window shows now: "hover" (the text under the crosshair), "build" (the chosen piece), "recipe", "icons"
    /// (how many).
    [TestHook("KyPerformanceAndNetworking.windowText")]
    private static string WindowText(string window)
    {
        return window switch
        {
            "hover" => Hud.instance.m_hoverName.text,
            "build" => Hud.instance.m_buildSelection.text,
            "recipe" => InventoryGui.instance.m_recipeName.text,
            "icons" => IconList(Hud.instance).Count(one => one != null && one.gameObject.activeSelf).ToString(),
            _ => throw new ArgumentException($"unknown window {window}")
        };
    }

    /// Keeps what the window shows now. Returns it.
    [TestHook("KyPerformanceAndNetworking.windowRemember")]
    private static string WindowRemember(string window)
    {
        Before[window] = WindowText(window);
        Player player = Player.m_localPlayer;
        ModLog.Info($"WindowTestHooks.WindowRemember: {window} shows {Before[window]}, " +
                    $"menu={Hud.IsPieceSelectionVisible()}, builds={player.InPlaceMode()}, " +
                    $"chosen={player.GetSelectedPiece()?.name}");
        return Before[window];
    }

    /// Does the window show something else than what was kept?
    [TestHook("KyPerformanceAndNetworking.windowChanged")]
    private static bool WindowChanged(string window)
    {
        return WindowText(window) != Before[window];
    }

    /// The hammer has this piece chosen. Returns whether the player can build it.
    [TestHook("KyPerformanceAndNetworking.pieceChoose")]
    private static bool PieceChoose(string prefab)
    {
        Player.m_localPlayer.SetSelectedPiece(ZNetScene.instance.GetPrefab(prefab).GetComponent<Piece>());
        Piece chosen = Player.m_localPlayer.GetSelectedPiece();
        return chosen != null && Utils.GetPrefabName(chosen.gameObject) == prefab;
    }

    /// Opens the bag with the recipes the hands can make, or closes it. Returns whether it is open.
    [TestHook("KyPerformanceAndNetworking.bagOpen")]
    private static bool BagOpen(bool open)
    {
        if (open)
        {
            InventoryGui.instance.Show(null);
        }
        else
        {
            InventoryGui.instance.Hide();
        }

        return open;
    }

    /// Chooses the recipe with this number in the list. Returns the number.
    [TestHook("KyPerformanceAndNetworking.recipeChoose")]
    private static int RecipeChoose(int number)
    {
        AccessTools.Method(typeof(InventoryGui), "SetRecipe")
            .Invoke(InventoryGui.instance, new object[] { number, false });
        return number;
    }

    /// The player gets a status effect, or loses it. Returns whether he has it.
    [TestHook("KyPerformanceAndNetworking.effect")]
    private static bool Effect(string name, bool on)
    {
        SEMan effects = Player.m_localPlayer.GetSEMan();
        int kind = name.GetStableHashCode();
        if (on)
        {
            effects.AddStatusEffect(kind, true);
        }
        else
        {
            effects.RemoveStatusEffect(kind);
        }

        return effects.GetStatusEffect(kind) != null;
    }
}
