// FishAtEdgePatch.cs - No fish appears where it would swim beyond the end of the world (OPT-02).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>No fish appears where it would swim beyond the end of the world (OPT-02).</summary>
[HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood")]
internal static class FishAtEdgePatch
{
    internal static void Postfix(SpawnSystem.SpawnData spawn, Vector3 spawnPoint, ref bool __result)
    {
        if (__result && ServerChoice.Allows && spawn.m_prefab.TryGetComponent(out Fish fish))
        {
            __result = WorldEdge.Holds(Utils.LengthXZ(spawnPoint), fish.m_swimRange);
            GameplayFeature.Fish.Counter.Count(__result);
        }

        if (RuleLog.Due("FishAtEdgePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FishAtEdgePatch", RuleLog.DetailSeconds, $"FishAtEdgePatch: good={__result}");
        }
    }
}
