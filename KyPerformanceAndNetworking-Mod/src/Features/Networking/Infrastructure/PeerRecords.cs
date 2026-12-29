// PeerRecords.cs - The records of the world, as one player's send list asks about them (NET-06).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>The records of the world, as one player's send list asks about them (NET-06).</summary>
internal sealed class PeerRecords : IRecordView<ZDO>
{
    private const float CellMetres = 16f;

    private static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> FindObjects =
        AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
            AccessTools.Method(typeof(ZDOMan), "FindObjects"));

    private readonly ZDOMan _man;
    private readonly ZDOMan.ZDOPeer _peer;
    private readonly HashSet<ZoneSystem.SectorIndex> _visited = new();

    internal PeerRecords(ZDOMan man, ZDOMan.ZDOPeer peer)
    {
        _man = man;
        _peer = peer;
        ModLog.Verbose($"PeerRecords: made for a player with {peer.m_zdos.Count} known record(s)");
    }

    /// <summary>Is there something above that keeps a record back for now? Nobody asked: nothing waits.</summary>
    internal static Func<ZDO, bool> KeepsBack { get; set; }

    // a record object that was given back to the game's pool is not valid any more
    public bool Owes(ZDO record)
    {
        return RuleLog.Decision("PeerRecords.Owes", record.IsValid() && _peer.ShouldSend(record) &&
                                                    (KeepsBack == null || !KeepsBack(record)));
    }

    public uint ZoneOf(ZDO record)
    {
        return RuleLog.Decision("PeerRecords.ZoneOf", record.GetSectorIndex().Sector);
    }

    public bool IsSeenFromFar(ZDO record)
    {
        return RuleLog.Decision("PeerRecords.IsSeenFromFar", record.Distant);
    }

    // the same order as for the packets
    public (SendClass Kind, float Value) Rank(ZDO record)
    {
        return RuleLog.Decision("PeerRecords.Rank", RecordOrder.Rank(record, _peer.m_peer.m_refPos, _peer, Time.time));
    }

    public (int East, int North) CellOf(ZDO record)
    {
        Vector3 place = record.GetPosition();
        return RuleLog.Decision("PeerRecords.CellOf",
            (Mathf.FloorToInt(place.x / CellMetres), Mathf.FloorToInt(place.z / CellMetres)));
    }

    public int Ring((int East, int North) cell)
    {
        Vector3 place = _peer.m_peer.m_refPos;
        float east = cell.East + 0.5f - place.x / CellMetres;
        float north = cell.North + 0.5f - place.z / CellMetres;
        return RuleLog.Decision("PeerRecords.Ring", (int)Mathf.Sqrt(east * east + north * north));
    }

    public bool GoesFirst(ZDO record)
    {
        return RuleLog.Decision("PeerRecords.GoesFirst",
            record.Type == ZDO.ObjectType.Terrain || Rank(record).Kind != SendClass.World);
    }

    // the game's own way for one zone; it knows that portals are kept apart
    public void Walk(uint zone, List<ZDO> all)
    {
        _visited.Clear();
        FindObjects(_man, ZoneSystem.IndexToSector(zone), all, _visited);
        if (RuleLog.Due("PeerRecords.Walk", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PeerRecords.Walk", RuleLog.DetailSeconds, $"PeerRecords.Walk: zone {zone}, {all.Count} now");
        }
    }
}
