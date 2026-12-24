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
///     transpiler, because only the two lines that store and read the amount change in a long method.
/// </summary>
[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.UpdateWear))]
internal static class SettlingSnowPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        FieldInfo snow = AccessTools.Field(typeof(ZDOVars), "s_snow");
        List<int> places = Enumerable.Range(0, code.Count).Where(i => Equals(code[i].operand, snow)).ToList();
        if (places.Count != 2)
        {
            throw new InvalidOperationException($"expected the snow at two places, found {places.Count}");
        }

        Replace(code, places[0], nameof(ZDO.Set), nameof(SettlingSnow.Store));
        Replace(code, places[1], nameof(ZDO.GetFloat), nameof(SettlingSnow.Read));
        ModLog.Verbose($"SettlingSnowPatch: two places replaced, returns {code.Count} line(s)");
        return code;
    }

    // the next call after the name of the value is the one that stores or reads it
    private static void Replace(List<CodeInstruction> code, int name, string method, string ours)
    {
        int call = code.FindIndex(name, line => line.opcode == OpCodes.Callvirt || line.opcode == OpCodes.Call);
        if (!(code[call].operand is MethodInfo found) || found.DeclaringType != typeof(ZDO) || found.Name != method ||
            found.GetParameters().Length != 2 || found.GetParameters()[1].ParameterType != typeof(float))
        {
            throw new InvalidOperationException($"expected ZDO.{method} for the snow, found {code[call].operand}");
        }

        code[call].opcode = OpCodes.Call;
        code[call].operand = AccessTools.Method(typeof(SettlingSnow), ours);
        ModLog.Verbose($"SettlingSnowPatch.Replace: {method} at line {call}");
    }
}
