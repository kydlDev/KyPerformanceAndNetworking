// LureSpawnPatch.cs - A creature that a love potion attracts appears more often (OPT-01).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A creature that a love potion attracts appears more often (OPT-01).</summary>
[HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
internal static class LureSpawnPatch
{
    // what an event brings is no matter of a potion
    internal static void Prefix(ref List<SpawnSystem.SpawnData> spawners, bool eventSpawners,
        List<Player> ___m_tempNearPlayers)
    {
        try
        {
            spawners = eventSpawners ? spawners : Lures.Attracted(spawners, ___m_tempNearPlayers);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"LureSpawnPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Potion, ex);
        }
    }
}
