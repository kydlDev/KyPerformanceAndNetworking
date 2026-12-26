// SettlingSnowPatch.cs - Snow that settles on buildings is not sent and saved again every second (BIO-01).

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
///     Snow that settles on buildings is not sent and saved again every second (BIO-01). Written for Valheim 1.0.32; a
///     transpiler, because only three lines change in a long method. The third stores the support of a piece that is
///     far away (NET-33).
/// </summary>
[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.UpdateWear))]
internal static class SettlingSnowPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        FieldInfo snow = AccessTools.Field(typeof(ZDOVars), "s_snow");
        var places = Enumerable.Range(0, code.Count).Where(i => Equals(code[i].operand, snow)).ToList();
        if (places.Count != 2)
        {
            throw new InvalidOperationException($"expected the snow at two places, found {places.Count}");
        }

        FieldInfo support = AccessTools.Field(typeof(ZDOVars), "s_support");
        var full = Enumerable.Range(0, code.Count).Where(i => Equals(code[i].operand, support)).ToList();
        if (full.Count != 1)
        {
            throw new InvalidOperationException($"expected the support at one place, found {full.Count}");
        }

        Replace(code, places[0], nameof(ZDO.Set), AccessTools.Method(typeof(SettlingSnow), nameof(SettlingSnow.Store)));
        Replace(code, places[1], nameof(ZDO.GetFloat),
            AccessTools.Method(typeof(SettlingSnow), nameof(SettlingSnow.Read)));
        Replace(code, full[0], nameof(ZDO.Set), AccessTools.Method(typeof(BorderSupport), nameof(BorderSupport.Store)));
        ModLog.Verbose($"SettlingSnowPatch: three places replaced, returns {code.Count} line(s)");
        return code;
    }

    // the next call after the name of the value is the one that stores or reads it
    private static void Replace(List<CodeInstruction> code, int name, string method, MethodInfo ours)
    {
        int call = code.FindIndex(name, line => line.opcode == OpCodes.Callvirt || line.opcode == OpCodes.Call);
        if (!(code[call].operand is MethodInfo found) || found.DeclaringType != typeof(ZDO) || found.Name != method ||
            found.GetParameters().Length != 2 || found.GetParameters()[1].ParameterType != typeof(float))
        {
            throw new InvalidOperationException($"expected ZDO.{method} there, found {code[call].operand}");
        }

        code[call].opcode = OpCodes.Call;
        code[call].operand = ours;
        ModLog.Verbose($"SettlingSnowPatch.Replace: {method} at line {call}");
    }
}
