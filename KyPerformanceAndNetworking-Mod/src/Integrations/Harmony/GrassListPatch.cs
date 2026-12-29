// GrassListPatch.cs - A list of grass begins with room for 64 plants instead of 1,024 (C09).

using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Domain;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A list of grass begins with room for 64 plants instead of 1,024 (C09).</summary>
[HarmonyPatch(typeof(InstanceRenderer), MethodType.Constructor)]
internal static class GrassListPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
    {
        var all = code.ToList();
        var lengths = all.Where(one => one.LoadsConstant(GrassRoom.Most)).ToList();
        lengths.ForEach(one =>
        {
            one.opcode = OpCodes.Ldc_I4;
            one.operand = GrassRoom.First;
        });
        RuleLog.Decision("GrassListPatch.Transpiler", lengths.Count);
        return all;
    }
}
