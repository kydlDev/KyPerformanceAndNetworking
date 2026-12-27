// SettledSupportPatch.cs - The three places where the game stores the support of a piece (NET-42).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The three places where the game stores the support of a piece (NET-42). Written for Valheim 1.0.32; a
///     transpiler, because only three lines change in a long method.
/// </summary>
[HarmonyPatch(typeof(WearNTear), "UpdateSupport")]
internal static class SettledSupportPatch
{
    private const int Expected = 3;

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        FieldInfo support = AccessTools.Field(typeof(ZDOVars), "s_support");
        MethodInfo set = AccessTools.Method(typeof(ZDO), nameof(ZDO.Set), new[] { typeof(int), typeof(float) });
        MethodInfo ours = AccessTools.Method(typeof(SettledSupport), nameof(SettledSupport.Store));
        var places = Enumerable.Range(0, code.Count).Where(i => Equals(code[i].operand, support)).ToList();
        var calls = places.Select(place => code.FindIndex(place, line => line.Calls(set))).ToList();
        if (places.Count != Expected || calls.Contains(-1) || calls.Distinct().Count() != Expected)
        {
            throw new InvalidOperationException($"expected the support at {Expected} places, found {places.Count}");
        }

        foreach (int call in calls)
        {
            code[call].opcode = OpCodes.Call;
            code[call].operand = ours;
        }

        ModLog.Verbose($"SettledSupportPatch: {calls.Count} places replaced, returns {code.Count} line(s)");
        return code;
    }
}
