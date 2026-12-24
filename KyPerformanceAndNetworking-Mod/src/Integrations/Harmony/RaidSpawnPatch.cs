// RaidSpawnPatch.cs - Raid creatures appear only in the area of the raid (FIX-24).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Raid creatures appear only in the area of the raid (FIX-24): a group whose middle would lie outside is not made.
///     Fights with a boss stay as they are.
/// </summary>
[HarmonyPatch(typeof(SpawnSystem), "FindBaseSpawnPoint")]
internal static class RaidSpawnPatch
{
    internal static void Postfix(SpawnSystem.SpawnData spawn, ref Vector3 spawnCenter, ref bool __result)
    {
        RandomEvent raid = RandEventSystem.instance.GetCurrentRandomEvent();
        List<SpawnSystem.SpawnData> kinds = RandEventSystem.instance.GetCurrentSpawners();
        bool ofRaid = kinds != null && kinds.Contains(spawn) && raid != null &&
                      raid == RandEventSystem.instance.GetActiveEvent();
        __result = __result && (!ofRaid || !ServerChoice.Allows || RaidArea.Holds(spawnCenter.x - raid.m_pos.x,
            spawnCenter.z - raid.m_pos.z, raid.m_eventRange));
        ModLog.Verbose($"RaidSpawnPatch: raid creature={ofRaid}, returns {__result}");
    }
}
