// FarZonesTestHook.cs - Lets a DrakesTestLab scene add objects to the list of what must exist. Never on in a game.

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The place in the game where a mod can keep far land alive: the list of objects that must exist near the player.
///     Only the scene with the far herd attaches it, and takes it off again.
/// </summary>
internal static class FarZonesTestHook
{
    private static HarmonyLib.Harmony _harmony;
    private static Action<List<ZDO>> _add;

    internal static void Attach(Action<List<ZDO>> add)
    {
        Detach();
        _add = add;
        _harmony = new HarmonyLib.Harmony($"{Plugin.ModGuid}.test.farZones");
        _harmony.Patch(AccessTools.Method(typeof(ZNetScene), "CreateObjects"),
            new HarmonyMethod(typeof(FarZonesTestHook), nameof(BeforeObjects)));
        ModLog.Verbose($"FarZonesTestHook.Attach: {_harmony.Id} for {add.Method.Name}");
    }

    internal static void Detach()
    {
        ModLog.Verbose($"FarZonesTestHook.Detach: attached before: {_harmony != null}");
        _harmony?.UnpatchSelf();
        _harmony = null;
        _add = null;
    }

    private static void BeforeObjects(List<ZDO> currentNearObjects)
    {
        int before = currentNearObjects.Count;
        _add?.Invoke(currentNearObjects);
        if (RuleLog.Due("FarZonesTestHook", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarZonesTestHook", RuleLog.DetailSeconds,
                $"FarZonesTestHook.BeforeObjects: {currentNearObjects.Count - before} far object(s) added");
        }
    }
}
