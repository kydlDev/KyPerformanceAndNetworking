// SeedForest.cs - Which trees will stand in land that nobody has visited yet (REN-18).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.FarView.Domain;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>
///     Which trees will stand in land that nobody has visited yet (REN-18). The game grows them from the number of the
///     world, so the same dice give the same trees. Here the height comes from the formula of the land and not from
///     finished ground, and what stands in the way is guessed from the shapes of the models. Only for the picture.
/// </summary>
internal sealed class SeedForest
{
    private const float ZoneHalf = 32f;
    private const float WaterHeight = 30f;
    private const float OneMetre = 1f;
    private const int TriesWhenForced = 50;
    private const int DeltaPoints = 10;

    // the numbers of the game
    private const int EastPrime = 4271;
    private const int NorthPrime = 9187;

    private static readonly Func<ZoneSystem, Vector2s, bool> Made =
        AccessTools.MethodDelegate<Func<ZoneSystem, Vector2s, bool>>(
            AccessTools.Method(typeof(ZoneSystem), "IsZoneGenerated"));

    private readonly (Vector3 Middle, float Radius)? _clear;
    private readonly Heightmap.Biome[] _corners;
    private readonly WorldGenerator _land = WorldGenerator.instance;
    private readonly Vector3 _middle;
    private readonly Footprints _taken = new();
    private int _next;

    internal SeedForest(Vector2s zone)
    {
        Zone = zone;
        _middle = ZoneSystem.GetZonePos(zone);
        _corners = new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }
            .Select(one => _land.GetBiome(_middle.x + one.Item1 * ZoneHalf, _middle.z + one.Item2 * ZoneHalf))
            .ToArray();
        bool there = ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance place);
        _clear = there && place.m_location.m_clearArea
            ? (place.m_position, place.m_location.m_exteriorRadius)
            : null;
        RuleLog.Verbose($"SeedForest: zone {zone.x} {zone.y}, place={there}");
    }

    /// <summary>Has its own switch: REN-18b.</summary>
    internal static bool IsOn { get; private set; }

    internal Vector2s Zone { get; }

    /// <summary>What was guessed so far.</summary>
    internal List<(int Kind, Matrix4x4 At)> Trees { get; } = new();

    /// <summary>Has somebody been there? Only a host knows it.</summary>
    internal static bool IsMade(Vector2s zone)
    {
        return RuleLog.Decision("SeedForest.IsMade", Made(ZoneSystem.instance, zone));
    }

    internal static void Switch(bool on)
    {
        RuleLog.Verbose($"SeedForest.Switch: {on}");
        IsOn = on;
        FarView.Forget();
    }

    /// <summary>One kind of tree. Expected outcome: false when all kinds are done.</summary>
    internal bool Step()
    {
        List<ZoneSystem.ZoneVegetation> all = ZoneSystem.instance.m_vegetation;
        ZoneSystem.ZoneVegetation kind = all[_next++];
        if (Matters(kind))
        {
            Random.State before = Random.state;
            Random.InitState(_land.GetSeed() + Zone.x * EastPrime + Zone.y * NorthPrime +
                             kind.m_prefab.name.GetStableHashCode());
            Grow(kind);
            Random.state = before;
        }

        return RuleLog.Decision("SeedForest.Step", _next < all.Count);
    }

    private bool Matters(ZoneSystem.ZoneVegetation kind)
    {
        bool here = kind.m_enable && !kind.m_surroundCheckVegetation && _corners.Any(one => (one & kind.m_biome) != 0);
        return RuleLog.Decision("SeedForest.Matters",
            here && (IsSeen(kind) || SolidShape.Of(kind.m_prefab).Length > 0));
    }

    // a tree that is drawn from afar; all else only takes up room
    private static bool IsSeen(ZoneSystem.ZoneVegetation kind)
    {
        return RuleLog.Decision("SeedForest.IsSeen", IsSeen(kind.m_prefab));
    }

    internal static bool IsSeen(GameObject prefab)
    {
        bool tree = prefab.GetComponent<TreeBase>() != null;
        return RuleLog.Decision("SeedForest.IsSeenModel",
            tree && FarKinds.Of(prefab.name.GetStableHashCode()).Count > 0);
    }

    private void Grow(ZoneSystem.ZoneVegetation kind)
    {
        int groups = Groups(kind);
        int tries = kind.m_forcePlacement ? groups * TriesWhenForced : groups;
        float half = ZoneHalf - kind.m_groupRadius;
        int grown = 0;
        for (int i = 0; i < tries && grown < groups; i++)
        {
            var at = new Vector3(Random.Range(_middle.x - half, _middle.x + half), 0f,
                Random.Range(_middle.z - half, _middle.z + half));
            if (!IsKeptOut(kind, at))
            {
                grown += Group(kind, at) ? 1 : 0;
            }
        }

        RuleLog.Decision("SeedForest.Grow", grown);
    }

    // a number below 1 is a chance
    private static int Groups(ZoneSystem.ZoneVegetation kind)
    {
        int groups = 1;
        if (kind.m_max >= 1f)
        {
            groups = Random.Range((int)kind.m_min, (int)kind.m_max + 1);
        }
        else if (Random.value > kind.m_max)
        {
            groups = 0;
        }
        else
        {
            // the dice say yes: one
        }

        return RuleLog.Decision("SeedForest.Groups", groups);
    }

    private bool IsKeptOut(ZoneSystem.ZoneVegetation kind, Vector3 at)
    {
        BiomeSector sector = _land.GetBiomeSector(at);
        bool elsewhere = kind.AltBiomeParent != null && !sector.AltBiomes.Any(one => one.m_name == kind.AltBiomeParent);
        return RuleLog.Decision("SeedForest.IsKeptOut",
            elsewhere || sector.AltBiomes.Any(one => one.m_blockVegetationNames.Contains(kind.m_name)));
    }

    private bool Group(ZoneSystem.ZoneVegetation kind, Vector3 middle)
    {
        int members = Random.Range(kind.m_groupSizeMin, kind.m_groupSizeMax + 1);
        bool any = false;
        for (int i = 0; i < members; i++)
        {
            Vector3 at = i == 0 ? middle : Beside(middle, kind.m_groupRadius);
            float turn = Random.Range(0, 360);
            float size = Random.Range(kind.m_scaleMin, kind.m_scaleMax);
            float x = Random.Range(0f - kind.m_randTilt, kind.m_randTilt);
            float z = Random.Range(0f - kind.m_randTilt, kind.m_randTilt);
            at.y = _land.GetHeight(at.x, at.z);
            Vector3 up = Up(at);
            if (!IsTaken(kind, at) && Fits(kind, at, up))
            {
                at.y += kind.m_groundOffset;
                bool leans = kind.m_chanceToUseGroundTilt > 0f && Random.value <= kind.m_chanceToUseGroundTilt;
                Quaternion turned = leans
                    ? Quaternion.LookRotation(Vector3.Cross(up, Quaternion.Euler(0f, turn, 0f) * Vector3.forward), up)
                    : Quaternion.Euler(x, turn, z);
                Put(kind, Matrix4x4.TRS(at, turned, Vector3.one * size));
                Spend(DiceOfAwake(kind.m_prefab));
                any = true;
            }
        }

        return RuleLog.Decision("SeedForest.Group", any);
    }

    /// <summary>
    ///     The game creates the plant while its sequence of the zone runs, and some parts throw dice as they wake: the
    ///     fading in of far models, a pickable that grows back, a rock of many parts. Without the same throws only the
    ///     first plant of a kind stands where it is guessed. The fading throws only further than 20 m from the camera,
    ///     as all unvisited land is.
    /// </summary>
    internal static int DiceOfAwake(GameObject prefab)
    {
        int fading = prefab.GetComponentsInChildren<LodFadeInOut>().Count(one => one.GetComponent<LODGroup>() != null);
        int growing = prefab.GetComponentsInChildren<Pickable>().Count(one => one.m_respawnTimeMinutes > 0f);
        return RuleLog.Decision("SeedForest.DiceOfAwake",
            fading + growing + prefab.GetComponentsInChildren<MineRock5>().Length);
    }

    internal static void Spend(int dice)
    {
        for (int i = 0; i < dice; i++)
        {
            _ = Random.value;
        }

        RuleLog.Verbose($"SeedForest.Spend: {dice}");
    }

    private bool IsTaken(ZoneSystem.ZoneVegetation kind, Vector3 at)
    {
        return RuleLog.Decision("SeedForest.IsTaken", kind.m_blockCheck && _taken.Covers(at.x, at.z));
    }

    private void Put(ZoneSystem.ZoneVegetation kind, Matrix4x4 at)
    {
        foreach ((Vector3 middle, float radius) in SolidShape.Of(kind.m_prefab))
        {
            Vector3 there = at.MultiplyPoint3x4(middle);
            _taken.Add(there.x, there.z, radius * at.lossyScale.x);
        }

        if (IsSeen(kind))
        {
            Trees.Add((kind.m_prefab.name.GetStableHashCode(), at));
        }

        RuleLog.Verbose($"SeedForest.Put: {kind.m_prefab.name}, {_taken.Count} spot(s) taken");
    }

    private static Vector3 Beside(Vector3 middle, float radius)
    {
        float angle = Random.value * Mathf.PI * 2f;
        float far = Random.Range(0f, radius);
        return RuleLog.Decision("SeedForest.Beside",
            middle + new Vector3(Mathf.Sin(angle) * far, 0f, Mathf.Cos(angle) * far));
    }

    private Vector3 Up(Vector3 at)
    {
        float east = _land.GetHeight(at.x + OneMetre, at.z) - at.y;
        float north = _land.GetHeight(at.x, at.z + OneMetre) - at.y;
        return RuleLog.Decision("SeedForest.Up", new Vector3(-east, OneMetre, -north).normalized);
    }

    // in the order of the game, because one of the questions throws dice too
    private bool Fits(ZoneSystem.ZoneVegetation kind, Vector3 at, Vector3 up)
    {
        bool one = _corners.All(corner => corner == _corners[0]);
        Heightmap.Biome biome = one ? _corners[0] : _land.GetBiome(at.x, at.z);
        Heightmap.BiomeArea area = one ? Heightmap.BiomeArea.Median : Heightmap.BiomeArea.Edge;
        var ground = new TreeGround(at.y - WaterHeight, up.y, Utils.LengthXZ(at));
        var rule = new TreeRule(kind.m_minAltitude, kind.m_maxAltitude, kind.m_minTilt, kind.m_maxTilt,
            kind.m_minDistanceFromCenter, kind.m_maxDistanceFromCenter);
        bool fits = (kind.m_biome & biome) != 0 && (kind.m_biomeArea & area) != 0 && rule.Allows(ground) &&
                    IsLevel(kind, at);
        return RuleLog.Decision("SeedForest.Fits", fits && IsWood(kind, at) && !IsCleared(at));
    }

    private bool IsLevel(ZoneSystem.ZoneVegetation kind, Vector3 at)
    {
        bool level = true;
        if (kind.m_terrainDeltaRadius > 0f)
        {
            float[] heights = Enumerable.Range(0, DeltaPoints).Select(_ => Random.insideUnitCircle)
                .Select(one => _land.GetHeight(at.x + one.x * kind.m_terrainDeltaRadius,
                    at.z + one.y * kind.m_terrainDeltaRadius)).ToArray();
            float delta = heights.Max() - heights.Min();
            level = delta <= kind.m_maxTerrainDelta && delta >= kind.m_minTerrainDelta;
        }

        return RuleLog.Decision("SeedForest.IsLevel", level);
    }

    private static bool IsWood(ZoneSystem.ZoneVegetation kind, Vector3 at)
    {
        float wood = kind.m_inForest ? WorldGenerator.GetForestFactor(at) : 0f;
        return RuleLog.Decision("SeedForest.IsWood",
            !kind.m_inForest || (wood >= kind.m_forestTresholdMin && wood <= kind.m_forestTresholdMax));
    }

    private bool IsCleared(Vector3 at)
    {
        bool cleared = _clear.HasValue && Mathf.Abs(at.x - _clear.Value.Middle.x) < _clear.Value.Radius &&
                       Mathf.Abs(at.z - _clear.Value.Middle.z) < _clear.Value.Radius;
        return RuleLog.Decision("SeedForest.IsCleared", cleared);
    }
}
