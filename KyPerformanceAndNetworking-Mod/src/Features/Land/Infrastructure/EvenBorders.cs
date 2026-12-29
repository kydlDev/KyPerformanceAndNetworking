// EvenBorders.cs - A tool at a tile border paints each point once (FIX-31).

using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Land.Infrastructure;

/// <summary>
///     A tool at a tile border paints each point once (FIX-31). Every tile near the tool paints its own points, and the
///     game also copies the points of the border to the tile beside it, which then paints them again. Snow gets a ridge
///     there. The copy is left out when the other tile paints by itself.
/// </summary>
internal static class EvenBorders
{
    // some tools paint half a metre beside the place they were used at
    private static readonly Vector3 Shift = new(0.5f, 0f, 0.5f);

    /// <param name="x">0 = west of this tile, 1 = the same column, 2 = east.</param>
    /// <param name="y">0 = south of this tile, 1 = the same row, 2 = north.</param>
    internal static bool PaintsItself(Heightmap ground, Vector3 tool, int x, int y, float radius)
    {
        float side = ground.m_width * ground.m_scale;
        Vector3 other = ground.transform.position + new Vector3((x - 1) * side, 0f, (y - 1) * side);
        bool itself = IsNear(other, tool, side, radius) && IsNear(other, tool + Shift, side, radius);
        EvenBordersFeature.Borders.Counter.Count(itself);
        return RuleLog.Decision("EvenBorders.PaintsItself", itself);
    }

    private static bool IsNear(Vector3 tile, Vector3 tool, float side, float radius)
    {
        float reach = side / 2f + radius;
        return RuleLog.Decision("EvenBorders.IsNear",
            Mathf.Abs(tool.x - tile.x) <= reach && Mathf.Abs(tool.z - tile.z) <= reach);
    }
}
