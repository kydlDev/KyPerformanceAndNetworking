// GroundThreadPatch.cs - The thread that builds the ground rests less and keeps more finished pieces (STR-08).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The thread that builds the ground rests less and keeps more finished pieces (STR-08). The game rests 10 ms after
///     each piece and throws the oldest away once 16 are waiting, so with a long view distance it builds some of them
///     again and again. Written for Valheim 1.0.32; a transpiler, because both numbers stand inside an endless loop.
///     The thread starts with the world, so a change counts from the next world on.
/// </summary>
[HarmonyPatch(typeof(HeightmapBuilder), "BuildThread")]
internal static class GroundThreadPatch
{
    private const int GameKept = 16;
    private const int GameRest = 10;

    // about 5 MB; the longest view distance needs 121 pieces, but they are used up while they are made
    private const int Kept = 64;
    private const int Rest = 1;

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        Replace(code, GameKept, Kept);
        Replace(code, GameRest, Rest);
        ModLog.Verbose($"GroundThreadPatch: keeps {Kept} piece(s), rests {Rest} ms");
        return code;
    }

    private static void Replace(List<CodeInstruction> code, int game, int own)
    {
        List<CodeInstruction> places = code.Where(line => line.LoadsConstant(game)).ToList();
        ModLog.Verbose($"GroundThreadPatch.Replace: {game} stands at {places.Count} place(s)");
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected {game} at one place, found {places.Count}");
        }

        places[0].opcode = System.Reflection.Emit.OpCodes.Ldc_I4;
        places[0].operand = own;
    }
}
