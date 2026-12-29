// PathMaps.cs - Path maps are only built again where something changed (SIM-11).

// kydl:read-only-observer - it decides when the game builds a path map; no creature is touched.

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>Path maps are only built again where something changed (SIM-11).</summary>
internal static class PathMaps
{
    private const float LookSeconds = 1f;
    private const float MovedMeters = 0.5f;

    private static readonly Type Piece = AccessTools.Inner(typeof(Pathfinding), "NavMeshTile");

    private static readonly AccessTools.FieldRef<object, Vector3Int> Number =
        AccessTools.FieldRefAccess<Vector3Int>(Piece, "m_tile");

    private static readonly AccessTools.FieldRef<object, float> BuiltAt =
        AccessTools.FieldRefAccess<float>(Piece, "m_buildTime");

    private static readonly PathMapRules Rules = new();
    private static readonly Dictionary<int, bool> Kinds = new();

    // ships, carts and logs, and where they were at the last look
    private static readonly Dictionary<ZNetView, Vector3> Movers = new();
    private static readonly List<ZNetView> Moved = new();
    private static float _nextLook;

    // what really was built: the game notes the time also when we left it out
    private static readonly Dictionary<Vector3Int, float> Built = new();

    internal static bool MustBuild(object piece)
    {
        Vector3Int number = Number(piece);
        float builtAt = BuiltAt(piece) < 0f || !Built.TryGetValue(number, out float known) ? -1f : known;
        bool told = LifecycleRules.IsAttached(BuildingsFeature.Support.State);
        bool must = !told || Rules.MustBuild(number.x, number.y, builtAt, Time.time);
        if (must)
        {
            Built[number] = Time.time;
        }

        CreaturesFeature.Paths.Counter.Count(must);
        if (RuleLog.Due("PathMaps.MustBuild", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMaps.MustBuild", RuleLog.DetailSeconds, $"PathMaps.MustBuild: {number}, returns {must}");
        }

        return must;
    }

    /// <summary>An object appeared or went away.</summary>
    internal static void Changed(ZNetView thing)
    {
        bool counts = Counts(thing);
        if (counts)
        {
            Vector3 place = thing.transform.position;
            Rules.Changed(place.x, place.z, 0f, Time.time);
            if (thing.TryGetComponent(out Rigidbody _))
            {
                Movers[thing] = place;
            }
        }

        if (RuleLog.Due("PathMaps.Changed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMaps.Changed", RuleLog.DetailSeconds, $"PathMaps.Changed: {thing.name}, " +
                                                                     $"counts={counts}");
        }
    }

    /// <summary>A whole area changed: ground, or a place with its rocks and walls.</summary>
    internal static void Changed(Vector3 center, float half)
    {
        Rules.Changed(center.x, center.z, half, Time.time);
        if (RuleLog.Due("PathMaps.ChangedArea", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMaps.ChangedArea", RuleLog.DetailSeconds, $"PathMaps.ChangedArea: {center}, {half:0}m");
        }
    }

    internal static void GroundRebuilt(Heightmap ground)
    {
        if (!ground.IsDistantLod)
        {
            Changed(ground.transform.position, ground.m_width * ground.m_scale * Units.Half);
        }

        if (RuleLog.Due("PathMaps.GroundRebuilt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMaps.GroundRebuilt", RuleLog.DetailSeconds,
                $"PathMaps.GroundRebuilt: far ground={ground.IsDistantLod}");
        }
    }

    /// <summary>Once a second: what stood somewhere else before has changed two places.</summary>
    internal static void Round(float now)
    {
        if (now >= _nextLook || now < _nextLook - LookSeconds)
        {
            _nextLook = now + LookSeconds;
            Moved.Clear();
            foreach (KeyValuePair<ZNetView, Vector3> mover in Movers)
            {
                if (mover.Key == null || Vector3.Distance(mover.Key.transform.position, mover.Value) > MovedMeters)
                {
                    Moved.Add(mover.Key);
                }
            }

            foreach (ZNetView mover in Moved)
            {
                Rules.Changed(Movers[mover].x, Movers[mover].z, 0f, now);
                Movers.Remove(mover);
                if (mover != null)
                {
                    Changed(mover);
                }
            }
        }

        if (RuleLog.Due("PathMaps.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMaps.Round", RuleLog.DetailSeconds, $"PathMaps.Round: {Movers.Count} thing(s) can " +
                                                                   $"move, {Moved.Count} did");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PathMaps.Forget: {Built.Count} piece(s), {Kinds.Count} kind(s)");
        Rules.Clear();
        Built.Clear();
        Kinds.Clear();
        Movers.Clear();
        Moved.Clear();
    }

    // what walks, flies or lies around is not part of a path map
    private static bool Counts(ZNetView thing)
    {
        // an object that goes away has no record any more
        int prefab = thing.GetZDO()?.GetPrefab() ?? Utils.GetPrefabName(thing.gameObject).GetStableHashCode();
        if (!Kinds.TryGetValue(prefab, out bool counts))
        {
            counts = thing.GetComponent<Character>() == null && thing.GetComponent<ItemDrop>() == null &&
                     thing.GetComponent<Projectile>() == null && thing.GetComponent<Fish>() == null;
            counts = counts && thing.GetComponentInChildren<Collider>(true) != null;
            Kinds[prefab] = counts;
        }

        if (RuleLog.Due("PathMaps.Counts", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMaps.Counts", RuleLog.DetailSeconds, $"PathMaps.Counts: {thing.name}, returns {counts}");
        }

        return counts;
    }
}
