// GroundAskedPatch.cs - Ground that a helper builds right now is not ordered again (STR-08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Ground that a helper builds right now is not ordered again (STR-08): the game asks again later.</summary>
[HarmonyPatch(typeof(HeightmapBuilder), "RequestTerrain")]
internal static class GroundAskedPatch
{
    internal static bool Prefix(HeightmapBuilder __instance, Vector3 center, int width, float scale, bool distantLod,
        WorldGenerator worldGen, ref HeightmapBuilder.HMBuildData __result)
    {
        bool inWork = GroundHelpers.IsInWork(__instance,
            new HeightmapBuilder.HMBuildData(center, width, scale, distantLod, worldGen));
        if (inWork)
        {
            __result = null;
        }

        return RuleLog.Decision("GroundAskedPatch", !inWork);
    }
}
