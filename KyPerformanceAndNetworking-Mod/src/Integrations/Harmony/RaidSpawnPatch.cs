// RaidSpawnPatch.cs - Raid creatures appear only in the area of the raid (FIX-24).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Raid creatures appear only in the area of the raid (FIX-24). Fights with a boss stay as they are.</summary>
[HarmonyPatch(typeof(SpawnSystem), "Spawn")]
internal static class RaidSpawnPatch
{
    internal static bool Prefix(Vector3 spawnPoint, bool eventSpawner)
    {
        RandomEvent raid = RandEventSystem.instance.GetCurrentRandomEvent();
        bool spawn = !eventSpawner || raid == null || raid != RandEventSystem.instance.GetActiveEvent() ||
                     !ServerChoice.Allows || RaidArea.Holds(spawnPoint.x - raid.m_pos.x, spawnPoint.z - raid.m_pos.z,
                         raid.m_eventRange);
        ModLog.Verbose($"RaidSpawnPatch: raid creature={eventSpawner}, returns {spawn}");
        return spawn;
    }
}
