// OwnershipZones.cs - Who takes care of what in a city, zone by zone instead of all in one frame (OWN-18).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Who takes care of what in a city, zone by zone instead of all in one frame (OWN-18). The rule for every record
///     is the game's own. Only where thousands of records lie around a player; elsewhere the game's method does it.
/// </summary>
internal static class OwnershipZones
{
    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>> Near =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>>("m_tempNearObjects");

    private static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> FindObjects =
        AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
            AccessTools.Method(typeof(ZDOMan), "FindObjects"));

    private static readonly Func<ZDOMan, Vector3, long, bool> IsNearItsOwner =
        AccessTools.MethodDelegate<Func<ZDOMan, Vector3, long, bool>>(AccessTools.Method(typeof(ZDOMan),
            "IsInPeerActiveArea"));

    private static readonly Queue<Step> Waiting = new();
    private static readonly HashSet<ZoneSystem.SectorIndex> Visited = new();
    private static int _records;

    /// <summary>Is a round still under way?</summary>
    internal static bool Busy => Waiting.Count > 0;

    /// <summary>
    ///     A player's turn. Expected outcome: true when his zones wait here now; false = too few records.
    /// </summary>
    internal static bool Takes(ZDOMan man, Vector3 place, long player)
    {
        SimulationDistance distance = ZNet.instance.GetSyncedSimulationDistance();
        Dictionary<uint, bool> zones = ZonesAroundPlayer.Of(ZoneSystem.GetZone(place),
            new SimulationDistance(distance.NearSimulationDistance, 0, distance.IsClassic));
        List<ZDO>[] sectors = Sectors(man);
        int all = 0;
        foreach (uint zone in zones.Keys)
        {
            all += sectors[zone]?.Count ?? 0;
        }

        bool takes = all > ZoneShare.Many && !CheckMode.On && !OtherMods.Use(typeof(ZDOMan), "ReleaseNearbyZDOS");
        if (takes)
        {
            foreach (KeyValuePair<uint, bool> zone in zones)
            {
                Waiting.Enqueue(new Step(zone.Key, zone.Value, place, player));
            }

            _records += all;
        }

        if (RuleLog.Due("OwnershipZones.Takes", RuleLog.StatusSeconds))
        {
            RuleLog.Every("OwnershipZones.Takes", RuleLog.StatusSeconds,
                $"OwnershipZones.Takes: {all} record(s) in {zones.Count} zone(s), returns {takes}");
        }

        return takes;
    }

    /// <summary>The zones of this frame.</summary>
    /// <param name="man">The game's records.</param>
    /// <param name="seconds">Length of the frame.</param>
    /// <param name="wentThrough">Told after every zone, with the game's list of its records.</param>
    internal static void Run(ZDOMan man, float seconds, Action<ZDOMan, Vector3, long> wentThrough)
    {
        int share = Busy ? ZoneShare.PerFrame(_records, seconds) : 0;
        int done = 0;
        while (done < share && Busy)
        {
            Step step = Waiting.Dequeue();
            List<ZDO> records = Near(man);
            records.Clear();
            Visited.Clear();
            FindObjects(man, ZoneSystem.IndexToSector(step.Zone), records, Visited);
            if (!step.IsNear)
            {
                records.RemoveAll(record => !record.Distant);
            }

            GiveOut(man, records, step);
            wentThrough(man, step.Place, step.Player);

            // an empty zone costs a little too
            done += records.Count + 1;
        }

        _records = Busy ? Math.Max(0, _records - done) : 0;
        if (RuleLog.Due("OwnershipZones.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipZones.Run", RuleLog.DetailSeconds,
                $"OwnershipZones.Run: {done} record(s) now, {Waiting.Count} zone(s) wait");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"OwnershipZones.Forget: {Waiting.Count} zone(s) waited");
        Waiting.Clear();
        _records = 0;
    }

    // the game's own rule: what left the player's area gets free, what is free or far from its owner becomes his
    private static void GiveOut(ZDOMan man, List<ZDO> records, Step step)
    {
        Vector2s middle = ZoneSystem.GetZone(step.Place);
        int given = 0;
        foreach (ZDO record in records)
        {
            Vector3 at = record.GetPosition();
            bool his = record.GetOwner() == step.Player;
            if (!record.Persistent)
            {
                // what is not saved stays with whoever made it
            }
            else if (his && !ZNetScene.InActiveArea(at, middle))
            {
                record.SetOwner(0L);
                given++;
            }
            else if (!his && (!record.HasOwner() || !IsNearItsOwner(man, at, record.GetOwner())) &&
                     ZNetScene.InActiveArea(at, middle))
            {
                record.SetOwner(step.Player);
                given++;
            }
            else
            {
                // it stays as it is
            }
        }

        if (RuleLog.Due("OwnershipZones.GiveOut", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipZones.GiveOut", RuleLog.DetailSeconds,
                $"OwnershipZones.GiveOut: {given} of {records.Count} changed hands");
        }
    }

    private readonly record struct Step
    {
        internal Step(uint zone, bool near, Vector3 place, long player)
        {
            Zone = zone;
            IsNear = near;
            Place = place;
            Player = player;
            if (RuleLog.Due("OwnershipZones.Step", RuleLog.DetailSeconds))
            {
                RuleLog.Every("OwnershipZones.Step", RuleLog.DetailSeconds, $"OwnershipZones.Step: zone {zone}, " +
                                                                            $"near={near}");
            }
        }

        internal uint Zone { get; }

        internal bool IsNear { get; }

        internal Vector3 Place { get; }

        internal long Player { get; }
    }
}
