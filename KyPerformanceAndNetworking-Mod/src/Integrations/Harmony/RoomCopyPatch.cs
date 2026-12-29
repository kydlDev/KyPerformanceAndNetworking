// RoomCopyPatch.cs - A room of a dungeon is copied from a lighter model (STR-24, STR-26).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A room of a dungeon is copied from a lighter model (STR-24, STR-26). A transpiler, because the copy is one call
///     in the middle of a long method.
/// </summary>
[HarmonyPatch(typeof(DungeonGenerator), "PlaceRoom", typeof(DungeonDB.RoomData), typeof(Vector3), typeof(Quaternion),
    typeof(RoomConnection), typeof(ZoneSystem.SpawnMode))]
internal static class RoomCopyPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = LightPlaces.Replace(instructions, nameof(LightPlaces.Room), 5);
        ModLog.Verbose($"RoomCopyPatch: returns {code.Count} instruction(s)");
        return code;
    }
}
