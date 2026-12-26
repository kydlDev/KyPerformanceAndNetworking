// GroundReadyPatch.cs - Ground that a helper builds right now is not ready yet and not ordered again (STR-08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Ground that a helper builds right now is not ready yet and not ordered again (STR-08).</summary>
[HarmonyPatch(typeof(HeightmapBuilder), "IsTerrainReady")]
internal static class GroundReadyPatch
{
    internal static bool Prefix(HeightmapBuilder __instance, Vector3 center, int width, float scale, bool distantLod,
        WorldGenerator worldGen, ref bool __result)
    {
        bool inWork = GroundHelpers.IsInWork(__instance,
            new HeightmapBuilder.HMBuildData(center, width, scale, distantLod, worldGen));
        __result &= !inWork;
        return RuleLog.Decision("GroundReadyPatch", !inWork);
    }
}
