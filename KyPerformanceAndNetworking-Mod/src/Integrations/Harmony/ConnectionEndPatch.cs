// ConnectionEndPatch.cs - A player who leaves does not stop the server (NET-26).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A player who leaves does not stop the server (NET-26). Written for Valheim 1.0.32; a transpiler, because only
///     the sleep and one answer in the middle of the method are replaced.
/// </summary>
[HarmonyPatch(typeof(ZSteamSocket), nameof(ZSteamSocket.Close))]
internal static class ConnectionEndPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        CodeInstruction sleep = code[PlaceOf(code, "Sleep")];
        sleep.operand = AccessTools.Method(typeof(LeavingPlayers), nameof(LeavingPlayers.Pause));

        // the last argument: may the connection finish in the background?
        CodeInstruction finish = code[PlaceOf(code, "CloseConnection") - 1];
        if (finish.opcode != OpCodes.Ldc_I4_0)
        {
            throw new InvalidOperationException($"expected a no before CloseConnection, found {finish.opcode}");
        }

        finish.opcode = OpCodes.Call;
        finish.operand = AccessTools.Method(typeof(LeavingPlayers), nameof(LeavingPlayers.MayFinish));
        ModLog.Verbose($"ConnectionEndPatch: two places replaced, returns {code.Count} line(s)");
        return code;
    }

    private static int PlaceOf(List<CodeInstruction> code, string call)
    {
        List<int> places = Enumerable.Range(0, code.Count)
            .Where(i => code[i].operand is MethodInfo method && method.Name == call).ToList();
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected {call} at one place, found {places.Count}");
        }

        ModLog.Verbose($"ConnectionEndPatch.PlaceOf: {call}, returns {places[0]}");
        return places[0];
    }
}
