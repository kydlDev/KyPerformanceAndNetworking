// PassengerSpeedPatch.cs - A passenger's speed on deck is stored where the other players' games read it (CHK-01).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A passenger's speed on deck is stored where the other players' games read it (CHK-01). The game writes it over
///     the normal speed and reads it from a value nobody writes, so others see him jump from update to update. Players
///     without the mod profit too, because the reading side is the game's own. Written for Valheim 1.0.32; a
///     transpiler, because the wrong value stands in the middle of a long method.
/// </summary>
[HarmonyPatch(typeof(ZSyncTransform), "OwnerSync")]
internal static class PassengerSpeedPatch
{
    // the second instruction after the wrong one
    private const int Later = 2;
    
    private const int Expected = 1;

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        FieldInfo wrong = AccessTools.Field(typeof(ZDOVars), "s_velHash");
        FieldInfo right = AccessTools.Field(typeof(ZDOVars), "s_velRelHash");
        FieldInfo relative = AccessTools.Field(typeof(ZSyncTransform), "m_tempRelativeVel");
        int fixedPlaces = 0;
        for (int i = 0; i + Later < code.Count; i++)
        {
            // Set(s_velHash, this.m_tempRelativeVel): the value, the object, its field
            if (code[i].LoadsField(wrong) && code[i + Later].LoadsField(relative))
            {
                code[i].operand = right;
                fixedPlaces++;
            }
        }

        if (fixedPlaces != Expected)
        {
            throw new InvalidOperationException($"expected {Expected} place, found {fixedPlaces}");
        }

        ModLog.Verbose($"PassengerSpeedPatch: {fixedPlaces} place(s) changed");
        return code;
    }
}
