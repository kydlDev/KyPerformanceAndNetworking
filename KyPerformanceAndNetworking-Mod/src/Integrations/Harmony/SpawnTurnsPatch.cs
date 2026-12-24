// SpawnTurnsPatch.cs - Creatures that appear together are made one after the other (EXT-05).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Creatures that appear together are made one after the other (EXT-05).</summary>
[HarmonyPatch(typeof(SpawnSystem), "Spawn")]
internal static class SpawnTurnsPatch
{
    internal static bool Prefix(SpawnSystem __instance, SpawnSystem.SpawnData critter, Vector3 spawnPoint,
        bool eventSpawner)
    {
        bool run = SpawnTurns.Making;
        try
        {
            if (!run)
            {
                SpawnTurns.Add(__instance, critter, spawnPoint, eventSpawner);
            }
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"SpawnTurnsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Turns, ex);
        }

        ModLog.Verbose($"SpawnTurnsPatch: returns {run}");
        return run;
    }
}
