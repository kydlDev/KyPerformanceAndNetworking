// IceFacingPatch.cs - Standing on ice does not fill the log and turns nobody to the north (FIX-17).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Standing on ice does not fill the log and turns nobody to the north (FIX-17). Written for Valheim 1.0.32; a
///     transpiler, because the direction is calculated in the middle of a long method.
/// </summary>
// kydl:read-only-observer - it answers with the direction somebody has already; the game does the turning.
[HarmonyPatch(typeof(Character), "UpdateWalking")]
internal static class IceFacingPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        MethodInfo engine = AccessTools.Method(typeof(Quaternion), nameof(Quaternion.LookRotation),
            new[] { typeof(Vector3) });
        var places = Enumerable.Range(0, code.Count).Where(i => code[i].Calls(engine)).ToList();
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected 1 place, found {places.Count}");
        }

        code[places[0]].operand = AccessTools.Method(typeof(Facing), nameof(Facing.Of));
        code.Insert(places[0], new CodeInstruction(OpCodes.Ldarg_0));
        ModLog.Verbose($"IceFacingPatch: {places.Count} place(s) changed");
        return code;
    }
}
