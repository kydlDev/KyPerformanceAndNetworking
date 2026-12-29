// DoubleChunkRecordsPatch.cs - An object number that is there twice does not keep a world from loading (FIX-34).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>An object number that is there twice does not keep a world from loading (FIX-34).</summary>
[HarmonyPatch(typeof(ZDOMan), "LoadChunks")]
internal static class DoubleChunkRecordsPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = DoubleRecords.Replace(instructions, "ZDOMan.LoadChunks");
        ModLog.Verbose($"DoubleChunkRecordsPatch: returns {code.Count} instruction(s)");
        return code;
    }

    internal static void Postfix(ZDOMan __instance)
    {
        int doubles = DoubleRecords.Tidy(__instance);
        ModLog.Verbose($"DoubleChunkRecordsPatch: {doubles} taken out");
    }
}
