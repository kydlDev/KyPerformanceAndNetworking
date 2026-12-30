// LoopForest.cs - The trees of an unvisited zone, placed by the game's own loop (REN-18, under comparison).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.FarView.Domain;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>
///     What the game's loop needs for a zone that is not there: its ground data as the game builds it for a tile, the
///     spots that are taken and the clear area of a place. The calls of the loop that need a finished zone or that make
///     objects come here (the copy of the loop is made by VegetationLoopPatch). Nothing is spawned.
/// </summary>
internal sealed class LoopForest
{
    private const int Width = 64;
    private const int Points = Width + 1;
    private const int Half = Width / 2;
    private const float WaterHeight = 30f;
    private const float MaskShift = 0.5f;
    private const float CornerReach = 1.414f;
    private const int DeltaPoints = 10;

    private readonly (Vector3 Middle, float Radius)? _clear;
    private readonly HeightmapBuilder.HMBuildData _data;
    private readonly Footprints _taken = new();
    private GameObject _double;
    private (GameObject Prefab, Vector3 At, Quaternion Turned)? _open;
    private float _scale;

    internal LoopForest(Vector2s zone)
    {
        Zone = zone;
        Middle = ZoneSystem.GetZonePos(zone);
        // waits for the builder thread: for a comparison in a test, not for a frame of play
        _data = HeightmapBuilder.instance.RequestTerrainSync(Middle, Width, 1f, false, WorldGenerator.instance);
        bool there = ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance place);
        _clear = there && place.m_location.m_clearArea
            ? (place.m_position, place.m_location.m_exteriorRadius)
            : null;
        RuleLog.Verbose($"LoopForest: zone {zone.x} {zone.y}, place={there}");
    }

    /// <summary>The zone whose loop runs now.</summary>
    internal static LoopForest Now { get; set; }

    internal Vector2s Zone { get; }

    internal Vector3 Middle { get; }

    internal List<(int Kind, Matrix4x4 At)> Trees { get; } = new();

    /// <summary>In place of creating a plant: it is noted, and the dice of its waking are thrown.</summary>
    internal static GameObject Note(GameObject prefab, Vector3 at, Quaternion turned)
    {
        LoopForest forest = Now;
        forest.Close();
        if (forest._double == null)
        {
            forest._double = new GameObject("KyTreeGuess");
        }

        forest._double.transform.localScale = prefab.transform.localScale;
        forest._open = (prefab, at, turned);
        forest._scale = 0f;
        SeedForest.Spend(SeedForest.DiceOfAwake(prefab));
        RuleLog.Verbose($"LoopForest.Note: {prefab.name}");
        return forest._double;
    }

    internal static void Scale(ZNetView view, Vector3 scale)
    {
        Now._scale = scale.x;
        RuleLog.Verbose($"LoopForest.Scale: {scale.x}, view there: {view != null}");
    }

    internal static bool Blocked(ZoneSystem zones, Vector3 at)
    {
        Now.Close();
        return RuleLog.Decision("LoopForest.Blocked", zones != null && Now._taken.Covers(at.x, at.z));
    }

    internal static void Ground(ZoneSystem zones, ref Vector3 p, out Vector3 normal, out Heightmap.Biome biome,
        out Heightmap.BiomeArea area, out Heightmap map)
    {
        p.y = Now.Height(p, out normal);
        biome = Now.BiomeAt(p);
        area = Now.IsEdge() ? Heightmap.BiomeArea.Edge : Heightmap.BiomeArea.Median;
        map = null;
        RuleLog.Verbose($"LoopForest.Ground: {p.y}, zones there: {zones != null}");
    }

    // a rock that a plant snaps to cannot be known before the zone is there
    internal static bool NoSolid(ZoneSystem zones, Vector3 at, out float height, out Vector3 normal)
    {
        height = at.y;
        normal = Vector3.up;
        return RuleLog.Decision("LoopForest.NoSolid", zones == null);
    }

    internal static float Mask(Heightmap map, Vector3 at)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(at.x - MaskShift - Now.Middle.x + MaskShift + Half), 0, Width);
        int z = Mathf.Clamp(Mathf.FloorToInt(at.z - MaskShift - Now.Middle.z + MaskShift + Half), 0, Width);
        float mask = Now._data.m_baseMask[z * Points + x].a;
        RuleLog.Verbose($"LoopForest.Mask: {mask}, map there: {map != null}");
        return mask;
    }

    internal static float Depth(Heightmap map, Vector3 at)
    {
        float east = Mathf.FloorToInt(at.x - Now.Middle.x + MaskShift + Half) / (float)Width;
        float north = Mathf.FloorToInt(at.z - Now.Middle.z + MaskShift + Half) / (float)Width;
        float top = Mathf.Lerp(Now.DepthAt(0, 0), Now.DepthAt(Width, 0), east);
        float bottom = Mathf.Lerp(Now.DepthAt(0, Width), Now.DepthAt(Width, Width), east);
        float depth = Mathf.Lerp(top, bottom, north);
        RuleLog.Verbose($"LoopForest.Depth: {depth}, map there: {map != null}");
        return depth;
    }

    internal static bool Has(Heightmap map, Heightmap.Biome biome)
    {
        bool has = Now._data.m_cornerBiomes.Any(one => (one.Biome & biome) != 0);
        return RuleLog.Decision("LoopForest.Has", map == null && has);
    }

    internal static void Delta(ZoneSystem zones, Vector3 middle, float radius, out float delta, out Vector3 downhill)
    {
        Vector3[] at = Enumerable.Range(0, DeltaPoints).Select(_ => Random.insideUnitCircle * radius)
            .Select(one => middle + new Vector3(one.x, 0f, one.y)).ToArray();
        float[] heights = at.Select(one => Now.Height(one, out _)).ToArray();
        float high = heights.Max();
        float low = heights.Min();
        delta = high - low;
        downhill = Vector3.Normalize(at[Array.IndexOf(heights, low)] - at[Array.IndexOf(heights, high)]);
        RuleLog.Verbose($"LoopForest.Delta: {delta}, zones there: {zones != null}");
    }

    internal static bool Cleared(ZoneSystem zones, object areas, Vector3 at)
    {
        (Vector3 Middle, float Radius)? clear = Now._clear;
        bool inside = clear.HasValue && Mathf.Abs(at.x - clear.Value.Middle.x) < clear.Value.Radius &&
                      Mathf.Abs(at.z - clear.Value.Middle.z) < clear.Value.Radius;
        return RuleLog.Decision("LoopForest.Cleared", zones != null && areas == null && inside);
    }

    /// <summary>Takes the plant noted last: its size is known only after it was noted.</summary>
    internal void Close()
    {
        if (_open is { } open)
        {
            (GameObject prefab, Vector3 at, Quaternion turned) = open;
            _open = null;
            float size = _scale > 0f ? _scale : _double.transform.localScale.x;
            var placed = Matrix4x4.TRS(at, turned, Vector3.one * size);
            foreach ((Vector3 middle, float radius) in SolidShape.Of(prefab))
            {
                Vector3 there = placed.MultiplyPoint3x4(middle);
                _taken.Add(there.x, there.z, radius * size);
            }

            if (SeedForest.IsSeen(prefab))
            {
                Trees.Add((prefab.name.GetStableHashCode(), placed));
            }

            RuleLog.Verbose($"LoopForest.Close: {prefab.name}, size {size}");
        }
    }

    internal void Done()
    {
        Close();
        if (_double != null)
        {
            Object.Destroy(_double);
        }

        RuleLog.Verbose($"LoopForest.Done: {Trees.Count} tree(s)");
    }

    private float DepthAt(int x, int z)
    {
        float depth = Mathf.Max(0f, WaterHeight - _data.m_baseHeights[z * Points + x]);
        RuleLog.Verbose($"LoopForest.DepthAt: {x} {z}, {depth}");
        return depth;
    }

    // on the two triangles of a square of the ground, as the game's collider is built
    private float Height(Vector3 at, out Vector3 normal)
    {
        float east = Mathf.Clamp(at.x - Middle.x + Half, 0f, Width);
        float north = Mathf.Clamp(at.z - Middle.z + Half, 0f, Width);
        int x = Mathf.Min((int)east, Width - 1);
        int z = Mathf.Min((int)north, Width - 1);
        List<float> heights = _data.m_baseHeights;
        float low = heights[z * Points + x];
        float right = heights[z * Points + x + 1];
        float up = heights[(z + 1) * Points + x];
        float far = heights[(z + 1) * Points + x + 1];
        float u = east - x;
        float v = north - z;
        bool first = u + v <= 1f;
        float slopeEast = first ? right - low : far - up;
        float slopeNorth = first ? up - low : far - right;
        float height = first
            ? low + u * slopeEast + v * slopeNorth
            : far - (1f - u) * slopeEast - (1f - v) * slopeNorth;
        normal = new Vector3(-slopeEast, 1f, -slopeNorth).normalized;
        RuleLog.Verbose($"LoopForest.Height: {height}");
        return height;
    }

    private bool IsEdge()
    {
        BiomeSector[] corners = _data.m_cornerBiomes;
        return RuleLog.Decision("LoopForest.IsEdge", corners.Any(one => one.Biome != corners[0].Biome));
    }

    // the corner that is nearest weighs most, as the game weighs it
    private Heightmap.Biome BiomeAt(Vector3 at)
    {
        float east = (at.x - Middle.x) / Width + MaskShift;
        float north = (at.z - Middle.z) / Width + MaskShift;
        Heightmap.Biome biome = _data.m_cornerBiomes
            .Select((one, i) => (one.Biome, Weight: Mathf.Pow(
                CornerReach - new Vector2(east - i % 2, north - i / 2).magnitude, 3f)))
            .GroupBy(one => one.Biome)
            .OrderByDescending(group => group.Sum(one => one.Weight))
            .First().Key;
        RuleLog.Verbose($"LoopForest.BiomeAt: {biome}");
        return biome;
    }
}
