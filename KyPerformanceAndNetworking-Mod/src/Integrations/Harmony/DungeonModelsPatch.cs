// DungeonModelsPatch.cs - The models of a dungeon are given back only after its last room (STR-14).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The models of a dungeon are given back only after its last room (STR-14). The game does it, and lets the zone
///     count as loaded, right after it placed the rooms.
/// </summary>
[HarmonyPatch(typeof(DungeonGenerator), "ReleaseHeldReferences")]
internal static class DungeonModelsPatch
{
    internal static bool Prefix(DungeonGenerator __instance)
    {
        bool run = !RoomsByTime.IsWaiting(__instance);
        ModLog.Verbose($"DungeonModelsPatch: {__instance.name}, returns {run}");
        return run;
    }
}
