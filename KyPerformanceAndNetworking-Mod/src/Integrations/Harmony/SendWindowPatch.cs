// SendWindowPatch.cs - Puts the player's own limit in place of the game's fixed number of bytes (NET-03).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Puts the player's own limit in place of the game's fixed number of bytes (NET-03). A transpiler, because the
///     number stands in the middle of the method and everything around it stays the game's. Written for Valheim 1.0.32,
///     where the number is there exactly twice; otherwise the patch does not attach.
/// </summary>
[HarmonyPatch(typeof(ZDOMan), "SendZDOs")]
internal static class SendWindowPatch
{
    private const int Expected = 2;

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        int found = code.Count(line => line.LoadsConstant(SendRules.GameWindow));
        ModLog.Verbose($"SendWindowPatch: the number {SendRules.GameWindow} is there {found} time(s)");
        if (found != Expected)
        {
            throw new InvalidOperationException($"expected {SendRules.GameWindow} {Expected} times, found {found}");
        }

        var result = new List<CodeInstruction>(code.Count + Expected);
        string[] answers = { nameof(SendWindow.For), nameof(SendWindow.BatchEnd) };
        int place = 0;
        foreach (CodeInstruction line in code)
        {
            if (line.LoadsConstant(SendRules.GameWindow))
            {
                // argument 1 is the player; labels of the replaced line stay where they were
                result.Add(new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(line));
                result.Add(CodeInstruction.Call(typeof(SendWindow), answers[place]));
                place++;
            }
            else
            {
                result.Add(line);
            }
        }

        ModLog.Verbose($"SendWindowPatch: {result.Count} lines instead of {code.Count}");
        return result;
    }
}
