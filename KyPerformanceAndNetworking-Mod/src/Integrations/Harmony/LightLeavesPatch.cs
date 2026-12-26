// LightLeavesPatch.cs - A light that goes away leaves the common list of lights (SIM-29).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A light that goes away leaves the common list of lights (SIM-29). Written for Valheim 1.0.32; a transpiler,
///     because only the list it is written into changes.
/// </summary>
[HarmonyPatch(typeof(LightFlicker), "OnDisable")]
internal static class LightLeavesPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        MethodInfo game = AccessTools.Method(typeof(GraphicsSettingsManager), "remove_GraphicsSettingsChanged");
        var places = code.Where(line => game != null && line.Calls(game)).ToList();
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected the list of listeners at one place, found {places.Count}");
        }

        places[0].opcode = OpCodes.Call;
        places[0].operand = AccessTools.Method(typeof(LightListeners), nameof(LightListeners.Remove));
        ModLog.Verbose($"LightLeavesPatch: one place replaced, returns {code.Count} line(s)");
        return code;
    }
}
