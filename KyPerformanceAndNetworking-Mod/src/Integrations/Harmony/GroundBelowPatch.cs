// GroundBelowPatch.cs - Creatures look at the ground below them only when they moved (SIM-07).

// kydl:read-only-observer - it leaves out a look at the ground whose answer nobody uses; it moves nothing.

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Movement.Domain;
using KyPerformanceAndNetworking.Features.Movement.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Creatures look at the ground below them only when they moved (SIM-07).</summary>
[HarmonyPatch(typeof(Character), "UpdateLava")]
internal static class GroundBelowPatch
{
    // the game only uses the answer in the Ashlands and in the Deep North
    internal static bool Prefix(Character __instance, float dt, Heightmap.Biome ___m_lastBiome,
        Vector3 ___m_lastGroundHeight, Heightmap ___m_lastHeightmap, ref float ___m_lavaTimer,
        ref float ___m_aboveOrInLavaTimer)
    {
        bool run = true;
        try
        {
            Vector3 place = __instance.transform.position;
            bool matters = ___m_lastBiome is Heightmap.Biome.DeepNorth or Heightmap.Biome.AshLands ||
                           WorldGenerator.IsAshlands(place.x, place.z);
            run = !GroundLooks.MayKeep(___m_lastHeightmap != null, matters, place.x - ___m_lastGroundHeight.x,
                place.z - ___m_lastGroundHeight.z);
            if (!run)
            {
                ___m_lavaTimer += dt;
                ___m_aboveOrInLavaTimer += dt;
            }

            MovementFeature.Ground.Counter.Count(run);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GroundBelowPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Ground, ex);
        }

        if (RuleLog.Due("GroundBelowPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundBelowPatch", RuleLog.DetailSeconds, $"GroundBelowPatch: {__instance.name}, returns " +
                $"{run}");
        }

        return run;
    }
}
