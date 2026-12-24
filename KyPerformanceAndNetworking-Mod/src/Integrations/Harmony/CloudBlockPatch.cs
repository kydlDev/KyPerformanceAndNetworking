// CloudBlockPatch.cs - A file on its way into the cloud no longer takes a block of 100 MB (SAV-15).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Saving.Domain;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A file on its way into the cloud no longer takes a block of 100 MB (SAV-15). A world is saved in many small
///     files, and the game reserves the block for each of them. Written for Valheim 1.0.32; a transpiler, because only
///     the size in the middle of the method changes.
/// </summary>
[HarmonyPatch]
internal static class CloudBlockPatch
{
    // the class is not public, and it lies in a file of its own that only exists in the Steam version
    internal static MethodBase TargetMethod()
    {
        MethodBase target = AccessTools.Method(
            Assembly.Load("Splatform.Steam").GetType("Splatform.Steam.SteamCloud", true), "WriteFile");
        ModLog.Verbose($"CloudBlockPatch.TargetMethod: returns {target}");
        return target;
    }

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        List<int> places = Enumerable.Range(0, code.Count)
            .Where(i => code[i].opcode == OpCodes.Newarr && Equals(code[i].operand, typeof(byte))).ToList();
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected one new block of bytes, found {places.Count}");
        }

        // the second argument is the file
        code.InsertRange(places[0], new[]
        {
            new CodeInstruction(OpCodes.Ldarg_2),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CloudBlock), nameof(CloudBlock.Size)))
        });
        ModLog.Verbose($"CloudBlockPatch: one place changed, returns {code.Count} line(s)");
        return code;
    }
}
