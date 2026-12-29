// TileBorderPatch.cs - A tool at a tile border paints each point once (FIX-31).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Land.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A tool at a tile border paints each point once (FIX-31).</summary>
[HarmonyPatch(typeof(TerrainComp), "TryGetNeighbor")]
internal static class TileBorderPatch
{
    internal static bool Prefix(Heightmap ___m_hmap, Vector3 worldPos, int x, int y, float radius,
        ref TerrainComp __result)
    {
        bool itself = EvenBorders.PaintsItself(___m_hmap, worldPos, x, y, radius);
        __result = itself ? null : __result;
        return RuleLog.Decision("TileBorderPatch", !itself);
    }
}
