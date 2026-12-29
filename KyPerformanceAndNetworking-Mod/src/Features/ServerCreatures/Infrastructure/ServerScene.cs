// ServerScene.cs - The server makes the creatures around players, and only what they need (OWN-13).

// kydl:read-only-observer - the bodies are made and removed by the game's own methods.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>
///     The server makes the creatures around players, and only what they need (OWN-13): the ground, and what they can
///     bump into within three squares. A town without a creature nearby is not made. Areas of players that overlap
///     count once.
/// </summary>
internal static class ServerScene
{
    private const int Rings = 3;
    private const int MostCreatures = 300;
    private static readonly HashSet<ZDO> Found = new();
    private static readonly List<ZDO> Buffer = new();
    private static readonly List<ZDO> Wanted = new();
    private static readonly NeededCells Cells = new(Rings);
    private static readonly NeededCells Missing = new(1);
    private static readonly HashSet<Vector2s> Zones = new();

    private static readonly AccessTools.FieldRef<ZNetScene, List<ZDO>> Near =
        AccessTools.FieldRefAccess<ZNetScene, List<ZDO>>("m_tempCurrentObjects");

    private static readonly AccessTools.FieldRef<ZNetScene, List<ZDO>> Far =
        AccessTools.FieldRefAccess<ZNetScene, List<ZDO>>("m_tempCurrentDistantObjects");

    private static readonly Action<ZNetScene, List<ZDO>, List<ZDO>> Create =
        AccessTools.MethodDelegate<Action<ZNetScene, List<ZDO>, List<ZDO>>>(AccessTools.Method(typeof(ZNetScene),
            "CreateObjects"));

    private static readonly Action<ZNetScene, List<ZDO>, List<ZDO>> Remove =
        AccessTools.MethodDelegate<Action<ZNetScene, List<ZDO>, List<ZDO>>>(AccessTools.Method(typeof(ZNetScene),
            "RemoveObjects"));

    private static readonly Func<ZoneSystem, Vector2s, bool> Poke =
        AccessTools.MethodDelegate<Func<ZoneSystem, Vector2s, bool>>(AccessTools.Method(typeof(ZoneSystem),
            "PokeLocalZone"));

    private static readonly Func<ZoneSystem, Vector2s, bool> IsGenerated =
        AccessTools.MethodDelegate<Func<ZoneSystem, Vector2s, bool>>(AccessTools.Method(typeof(ZoneSystem),
            "IsZoneGenerated"));

    /// <summary>The wild creatures in reach of a player.</summary>
    internal static List<ZDO> Creatures { get; } = new();

    internal static int WantedCount => Wanted.Count;

    /// <summary>Looks what is needed around these places; once a second.</summary>
    internal static void Plan(IEnumerable<Vector3> places)
    {
        Forget();
        Collect(places);
        foreach (ZDO creature in Creatures)
        {
            Vector3 at = creature.GetPosition();
            Cells.Add(at.x, at.z);
            foreach (Vector3 side in new[] { Vector3.zero, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Zones.Add(ZoneSystem.GetZone(at + side * (Rings * NeededCells.Side)));
            }
        }

        foreach (ZDO record in Found.Where(IsNeeded))
        {
            Wanted.Add(record);
            if (!record.Created && ThingKinds.Of(record.GetPrefab()) == ThingKind.Obstacle)
            {
                Missing.Add(record.GetPosition().x, record.GetPosition().z);
            }
        }

        RuleLog.Verbose($"ServerScene.Plan: {Creatures.Count} creature(s) need {Wanted.Count} of {Found.Count} " +
                        $"thing(s) in {Zones.Count} zone(s)");
    }

    /// <summary>The game's own look at the scene, with what our creatures need in its list.</summary>
    internal static void Look(ZNetScene scene)
    {
        List<ZDO> near = Near(scene);
        List<ZDO> far = Far(scene);
        near.Clear();
        far.Clear();
        Vector2s here = ZoneSystem.GetZone(ZNet.instance.GetReferencePosition());
        SimulationDistance distance = ZNet.instance.GetSyncedSimulationDistance();
        ZDOMan.instance.FindSectorObjects(here, distance, near, far);

        // what the game has in its own list must not come twice
        int reach = distance.TotalSimulationDistance;
        near.AddRange(Wanted.Where(one => one.IsValid() && !IsWithin(one.GetSector(), here, reach)));
        Create(scene, near, far);
        Remove(scene, near, far);
        RuleLog.Decision("ServerScene.Look", near.Count);
    }

    /// <summary>Keeps the needed zones alive and makes at most one that is not there; ten times a second.</summary>
    internal static void KeepZones()
    {
        ZoneSystem system = ZoneSystem.instance;
        int made = 0;
        foreach (Vector2s zone in Zones)
        {
            // new land is made by the game's own way first
            bool there = system.IsZoneLoaded(zone);
            if (there || (made == 0 && IsGenerated(system, zone)))
            {
                made += Poke(system, zone) ? 1 : 0;
            }
        }

        RuleLog.Decision("ServerScene.KeepZones", made);
    }

    /// <summary>Is everything there that this creature can stand on or bump into?</summary>
    internal static bool IsReady(ZDO creature)
    {
        Vector3 at = creature.GetPosition();
        return RuleLog.Decision("ServerScene.IsReady",
            creature.Created && ZoneSystem.instance.IsZoneLoaded(at) && !Missing.Has(at.x, at.z));
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"ServerScene.Forget: {Wanted.Count} wanted");
        Found.Clear();
        Wanted.Clear();
        Creatures.Clear();
        Zones.Clear();
        Cells.Clear();
        Missing.Clear();
    }

    private static void Collect(IEnumerable<Vector3> places)
    {
        SimulationDistance full = ZNet.instance.GetSyncedSimulationDistance();
        var near = new SimulationDistance(full.NearSimulationDistance, 0, full.IsClassic);
        var all = places.ToList();
        foreach (Vector2s zone in all.Select(ZoneSystem.GetZone).Distinct())
        {
            Buffer.Clear();
            ZDOMan.instance.FindSectorObjects(zone, near, Buffer);
            Found.UnionWith(Buffer);
        }

        Creatures.AddRange(Found.Where(one => IsCandidate(one, all)).Take(MostCreatures));
        RuleLog.Decision("ServerScene.Collect", Creatures.Count);
    }

    private static bool IsCandidate(ZDO record, List<Vector3> places)
    {
        bool result = record.IsValid() && ThingKinds.Of(record.GetPrefab()) == ThingKind.Creature &&
                      !record.GetBool(ZDOVars.s_tamed);
        return RuleLog.Decision("ServerScene.IsCandidate",
            result && places.Exists(place => ZNetScene.InActiveArea(record.GetPosition(), place)));
    }

    // a player further away still counts for the question whether anybody is near
    private static bool IsNeeded(ZDO record)
    {
        Vector3 at = record.GetPosition();
        bool ours = record.Created && record.IsOwner();
        bool result = ThingKinds.Of(record.GetPrefab()) switch
        {
            ThingKind.Land => Zones.Contains(ZoneSystem.GetZone(at)),
            ThingKind.Being => !record.Persistent || Cells.Has(at.x, at.z),
            ThingKind.Nothing => false,
            _ => Cells.Has(at.x, at.z)
        };
        return RuleLog.Decision("ServerScene.IsNeeded", ours || result);
    }

    private static bool IsWithin(Vector2s zone, Vector2s middle, int reach)
    {
        return RuleLog.Decision("ServerScene.IsWithin",
            Mathf.Abs(zone.x - middle.x) <= reach && Mathf.Abs(zone.y - middle.y) <= reach);
    }
}
