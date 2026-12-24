// DungeonLeavesPatch.cs - A dungeon that goes away before its last room gives its models back (STR-14).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A dungeon that goes away before its last room gives its models back (STR-14).</summary>
[HarmonyPatch(typeof(DungeonGenerator), "OnDestroy")]
internal static class DungeonLeavesPatch
{
    internal static void Prefix(DungeonGenerator __instance)
    {
        ModLog.Verbose($"DungeonLeavesPatch.Prefix: {__instance.name}");
        RoomsByTime.Leaves(__instance, true);
    }

    // also when the game's method throws
    internal static void Finalizer(DungeonGenerator __instance)
    {
        ModLog.Verbose($"DungeonLeavesPatch.Finalizer: {__instance.name}");
        RoomsByTime.Leaves(__instance, false);
    }
}
