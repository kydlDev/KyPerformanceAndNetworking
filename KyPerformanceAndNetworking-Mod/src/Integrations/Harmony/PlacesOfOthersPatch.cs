// PlacesOfOthersPatch.cs - Moving the things of others tells the physics engine once per step (SIM-26).

// kydl:read-only-observer - it moves nothing itself, it only changes when the engine hears of it.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Moving the things of others tells the physics engine once per step (SIM-26). Written for Valheim 1.0.32; a
///     transpiler, because everything else in this method has to go on. Even movement (MOT-02) shares the method: its
///     answer is asked for here first.
/// </summary>
[HarmonyPatch(typeof(ZSyncTransform), "SyncPosition")]
internal static class PlacesOfOthersPatch
{
    private const int Places = 2;

    internal static bool Prefix(ZSyncTransform __instance, ref bool usedLocalRotation, ZNetView ___m_nview,
        Character ___m_character)
    {
        return RuleLog.Decision("PlacesOfOthersPatch.Prefix",
            SmoothFigureStep.GameMoves(__instance, ref usedLocalRotation, ___m_nview, ___m_character));
    }

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        MethodInfo game = AccessTools.Method(typeof(Physics), nameof(Physics.SyncTransforms));
        MethodInfo ours = AccessTools.Method(typeof(PhysicsNews), nameof(PhysicsNews.Moved));
        var calls = code.Where(line => line.operand is MethodInfo method && method == game).ToList();
        ModLog.Verbose($"PlacesOfOthersPatch: the engine is told at {calls.Count} place(s)");
        if (calls.Count != Places)
        {
            throw new InvalidOperationException($"expected {Places} messages to the engine, found {calls.Count}");
        }

        calls.ForEach(line => line.operand = ours);
        ModLog.Verbose($"PlacesOfOthersPatch.Transpiler: returns {code.Count} line(s)");
        return code;
    }
}

/// <summary>After the game has moved all things of others, the physics engine hears of it (SIM-26).</summary>
[HarmonyPatch(typeof(MonoUpdaters), "FixedUpdate")]
internal static class PhysicsNewsPatch
{
    private const string Round = "MonoUpdaters.FixedUpdate.ZSyncTransform";

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        int name = code.FindIndex(line => line.opcode == OpCodes.Ldstr && (string)line.operand == Round);
        int call = name < 0 ? -1 : code.FindIndex(name, line => line.operand is MethodInfo);
        ModLog.Verbose($"PhysicsNewsPatch: name at {name}, call at {call}");
        if (call < 0)
        {
            throw new InvalidOperationException($"{Round} was not found");
        }

        code.Insert(call + 1,
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PhysicsNews), nameof(PhysicsNews.Tell))));
        ModLog.Verbose($"PhysicsNewsPatch.Transpiler: returns {code.Count} line(s)");
        return code;
    }
}
