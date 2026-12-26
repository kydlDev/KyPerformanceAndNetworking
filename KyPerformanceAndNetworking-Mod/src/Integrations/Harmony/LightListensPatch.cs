// LightListensPatch.cs - A light that appears goes into one common list of lights (SIM-29).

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
///     A light that appears goes into one common list of lights (SIM-29). Written for Valheim 1.0.32; a transpiler,
///     because only the list it is written into changes.
/// </summary>
[HarmonyPatch(typeof(LightFlicker), "OnEnable")]
internal static class LightListensPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        MethodInfo game = AccessTools.Method(typeof(GraphicsSettingsManager), "add_GraphicsSettingsChanged");
        var places = code.Where(line => game != null && line.Calls(game)).ToList();
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected the list of listeners at one place, found {places.Count}");
        }

        places[0].opcode = OpCodes.Call;
        places[0].operand = AccessTools.Method(typeof(LightListeners), nameof(LightListeners.Add));
        ModLog.Verbose($"LightListensPatch: one place replaced, returns {code.Count} line(s)");
        return code;
    }
}
