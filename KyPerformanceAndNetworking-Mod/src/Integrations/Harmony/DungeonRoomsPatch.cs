// DungeonRoomsPatch.cs - A dungeon that was made before is put together over several frames (STR-14).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A dungeon that was made before is put together over several frames (STR-14).</summary>
[HarmonyPatch(typeof(DungeonGenerator), "Spawn")]
internal static class DungeonRoomsPatch
{
    internal static bool Prefix(DungeonGenerator __instance)
    {
        bool run = !FeatureBook.InWorld;
        try
        {
            if (!run)
            {
                RoomsByTime.Begin(__instance);
            }
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"DungeonRoomsPatch: all in one frame - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Dungeons, ex);
        }

        ModLog.Verbose($"DungeonRoomsPatch: {__instance.name}, returns {run}");
        return run;
    }
}
