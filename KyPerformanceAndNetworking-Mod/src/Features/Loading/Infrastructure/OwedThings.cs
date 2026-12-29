// OwedThings.cs - What a player has to get before his loading screen ends (STR-17).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>What a player has to get before his loading screen ends (STR-17).</summary>
internal static class OwedThings
{
    // from the feet of an animal to the middle of its floor, over the corner
    private const float EdgeMetres = FloorsNeeded.Reach * 1.5f;
    private static readonly List<ZDO> Records = new();

    /// <summary>What he has to get, and how far around the place he has everything then.</summary>
    internal static (List<ZDOID> Owed, float Reach) Find(ZNetPeer peer, ZDOMan.ZDOPeer data, Vector3 place)
    {
        Records.Clear();
        ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(place),
            new SimulationDistance(peer.m_simulationDistance.NearSimulationDistance, 0), Records);
        var near = Records.Where(record => IsNear(record, place) && data.ShouldSend(record) &&
                                           !QuietInsides.Waits(record)).ToList();

        // his screen does not wait for more than that either; the rest follows at once
        bool all = near.Count <= CreationPace.Nearest;
        List<ZDO> first = all
            ? near
            : near.OrderBy(record => Metres(record, place)).Take(CreationPace.Nearest).ToList();

        // an animal at the edge may stand on a floor that is not among them
        float reach = all ? ArrivalRules.Near : Mathf.Max(0f, Metres(first[first.Count - 1], place) - EdgeMetres);
        var owed = first.Select(record => record.m_uid).ToList();
        int looked = Records.Count;
        Records.Clear();
        ModLog.Verbose($"OwedThings.Find: {owed.Count} of {looked} record(s) within {reach:0} m");
        return (owed, reach);
    }

    /// <summary>It is gone from the world, or it was sent since he asked, or he has its newest state anyway.</summary>
    internal static bool HasIt(ZDOMan.ZDOPeer data, ZDOID id, float askedAt)
    {
        ZDO record = ZDOMan.instance.GetZDO(id);
        bool has = record == null || !data.ShouldSend(record) ||
                   (data.m_zdos.TryGetValue(id, out ZDOMan.ZDOPeer.PeerZDOInfo info) && info.m_syncTime >= askedAt);
        return RuleLog.Decision("OwedThings.HasIt", has);
    }

    private static bool IsNear(ZDO record, Vector3 place)
    {
        return RuleLog.Decision("OwedThings.IsNear", ArrivalRules.MustBeSent(
            record.Type == ZDO.ObjectType.Terrain, Utils.DistanceXZ(record.GetPosition(), place)));
    }

    // the ground counts as right beside him
    private static float Metres(ZDO record, Vector3 place)
    {
        bool ground = record.Type == ZDO.ObjectType.Terrain;
        return RuleLog.Decision("OwedThings.Metres", ground ? 0f : Utils.DistanceXZ(record.GetPosition(), place));
    }
}
