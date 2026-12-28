// RecordMeetingPatch.cs - Asks us which versions of a record are too old (NET-23, FIX-27).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Asks us which versions of a record are too old (NET-23, FIX-27). Written for Valheim 1.0.32; a transpiler,
///     because the comparison stands in the middle of the loop over all records of a message.
/// </summary>
[HarmonyPatch(typeof(ZDOMan), "RPC_ZDOData")]
internal static class RecordMeetingPatch
{
    private const int Before = 2;

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        MethodInfo number = AccessTools.PropertyGetter(typeof(ZDO), nameof(ZDO.DataRevision));
        MethodInfo readOwner = AccessTools.Method(typeof(ZPackage), nameof(ZPackage.ReadUShort));

        // "data <= record.DataRevision": the message's number, the record, its own number
        int compare = code.FindIndex(line => line.Calls(number));
        int owner = code.FindIndex(line => line.Calls(readOwner)) + 1;
        if (compare < Before || owner == 0 || !code[owner].IsStloc() || !code[compare - Before].IsLdloc())
        {
            throw new InvalidOperationException($"the comparison looks different: {compare}, {owner}");
        }

        code[compare] = new CodeInstruction(OpCodes.Call,
            AccessTools.Method(typeof(RecordMeeting), nameof(RecordMeeting.IgnoreUpTo)));
        code.InsertRange(compare, new[]
        {
            new CodeInstruction(code[compare - Before].opcode, code[compare - Before].operand),
            Load(code[owner])
        });
        ModLog.Verbose($"RecordMeetingPatch: changed at {compare}, owner number from {owner}");
        return code;
    }

    private static CodeInstruction Load(CodeInstruction store)
    {
        var short1 = new Dictionary<OpCode, OpCode>
        {
            [OpCodes.Stloc_0] = OpCodes.Ldloc_0,
            [OpCodes.Stloc_1] = OpCodes.Ldloc_1,
            [OpCodes.Stloc_2] = OpCodes.Ldloc_2,
            [OpCodes.Stloc_3] = OpCodes.Ldloc_3,
            [OpCodes.Stloc_S] = OpCodes.Ldloc_S,
            [OpCodes.Stloc] = OpCodes.Ldloc
        };
        ModLog.Verbose($"RecordMeetingPatch.Load: for {store}");
        return new CodeInstruction(short1[store.opcode], store.operand);
    }
}
