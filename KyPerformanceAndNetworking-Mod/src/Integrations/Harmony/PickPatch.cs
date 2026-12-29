// PickPatch.cs - A bush or crop is picked, also on a server without a player (FIX-29).

// kydl:read-only-observer - only asks for the number of a player, never moves anybody.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A bush or crop is picked, also on a server without a player (FIX-29).</summary>
[HarmonyPatch(typeof(Pickable), "RPC_Pick")]
internal static class PickPatch
{
    internal static void Prefix(Pickable __instance, long sender)
    {
        try
        {
            Picks.Begins?.Invoke(__instance, sender);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PickPatch: {ex.GetType().FullName}: {ex.Message}");
        }
    }

    // the number of the player is asked for by us, so it may be nobody
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
    {
        MethodInfo asks = AccessTools.Method(typeof(Character), nameof(Character.GetZDOID));
        var all = code.ToList();
        int changed = 0;
        foreach (CodeInstruction one in all.Where(one => one.Calls(asks)))
        {
            one.opcode = OpCodes.Call;
            one.operand = AccessTools.Method(typeof(Picks), nameof(Picks.IdOf));
            changed++;
        }

        ModLog.Verbose($"PickPatch.Transpiler: {changed} place(s)");
        return all;
    }

    // also after an error in the game's method
    internal static void Finalizer()
    {
        Picks.Ends?.Invoke();
        RuleLog.Decision("PickPatch.Finalizer", Picks.Ends != null);
    }
}
