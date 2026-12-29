// TiltNoisePatch.cs - How a creature leans is only stored when the others can see a difference (NET-44).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     How a creature leans is only stored when the others can see a difference (NET-44). On uneven ground it changes
///     by tiny steps all the time: a herd of moose alone sent it 430 times a second. Written for Valheim 1.0.32; a
///     transpiler, because only one comparison in the middle of the method changes.
/// </summary>
// kydl:read-only-observer - it only leaves out a value for the others; the creature itself does not change.
[HarmonyPatch(typeof(Character), "UpdateGroundTilt")]
internal static class TiltNoisePatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var places = Enumerable.Range(0, code.Count).Where(i =>
            code[i].Calls(AccessTools.Method(typeof(Quaternion), nameof(Quaternion.Equals),
                new[] { typeof(Quaternion) }))).ToList();
        if (places.Count != 2)
        {
            throw new InvalidOperationException($"expected two comparisons of the tilt, found {places.Count}");
        }

        // the first one is for the ground, the second one for players who run along walls
        code[places[0]].opcode = OpCodes.Call;
        code[places[0]].operand = AccessTools.Method(typeof(TiltNoisePatch), nameof(IsTold));
        code.Insert(places[0], new CodeInstruction(OpCodes.Ldarg_0));
        ModLog.Verbose($"TiltNoisePatch: one place changed, returns {code.Count} line(s)");
        return code;
    }

    // expected outcome: true when what the others know is good enough; the game then stores nothing
    private static bool IsTold(ref Quaternion now, Quaternion told, Character who)
    {
        bool tells = QuietRules.TellsTilt(Quaternion.Angle(now, told), now.Equals(Quaternion.identity),
            told.Equals(Quaternion.identity)) && !QuietMovers.WaitsUnseen(who.gameObject);
        RecordUnits.Tilts.Counter.Count(tells);
        return RuleLog.Decision("TiltNoisePatch.IsTold", !tells);
    }
}
