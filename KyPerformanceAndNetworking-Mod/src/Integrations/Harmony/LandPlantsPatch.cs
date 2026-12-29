// LandPlantsPatch.cs - The game wants to place all plants of new land (STR-32).

using System;
using System.Collections;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The game wants to place all plants of new land (STR-32).</summary>
[HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
internal static class LandPlantsPatch
{
    internal static bool Prefix(ZoneSystem __instance, Vector2s zoneID, Vector3 zoneCenterPos, Transform parent,
        Heightmap hmap, IList clearAreas, ZoneSystem.SpawnMode mode)
    {
        bool run = true;
        try
        {
            run = !NewLand.TryBegin(__instance, zoneID, zoneCenterPos, parent, hmap, clearAreas, mode);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"LandPlantsPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LandUnits.Plants, ex);
        }

        if (RuleLog.Due("LandPlantsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LandPlantsPatch", RuleLog.DetailSeconds, $"LandPlantsPatch: the game's method runs={run}");
        }

        return run;
    }
}
