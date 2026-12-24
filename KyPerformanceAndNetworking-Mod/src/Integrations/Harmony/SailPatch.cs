// SailPatch.cs - The cloth of a sail is only set up again when the sail moved (EXT-03).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Movement.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The cloth of a sail is only set up again when the sail moved (EXT-03). Written for Valheim 1.0.32; a transpiler,
///     because everything else in this method has to go on.
/// </summary>
[HarmonyPatch(typeof(Ship), "UpdateSailSize")]
internal static class SailPatch
{
    private const string GameCall = "SetParameterChange";

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        List<int> places = Enumerable.Range(0, code.Count)
            .Where(i => code[i].operand is MethodInfo method && method.Name == GameCall).ToList();
        ModLog.Verbose($"SailPatch: {GameCall} stands at {places.Count} place(s)");
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected {GameCall} at one place, found {places.Count}");
        }

        CodeInstruction call = code[places[0]];
        ShipSails.SetUp = MethodInvoker.GetHandler((MethodInfo)call.operand);
        call.opcode = OpCodes.Call;
        call.operand = AccessTools.Method(typeof(ShipSails), nameof(ShipSails.Changed));
        code.Insert(places[0], new CodeInstruction(OpCodes.Ldarg_0));
        ModLog.Verbose($"SailPatch: replaced, returns {code.Count} line(s)");
        return code;
    }
}
