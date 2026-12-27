// ClientList.cs - What a player's PC still has to tell the server, without sorting all of it each time (NET-41).

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     What a player's PC still has to tell the server, without sorting all of it each time (NET-41). While a base of
///     100,000 pieces comes up his PC takes care of all of them, and each one that changes waits to be told. The game
///     looks at every waiting one and sorts them for each packet: 10 ms, twenty times a second, for four minutes
///     (measured on 2026-12-27). With fewer than some thousand the game's own way goes on.
/// </summary>
internal static class ClientList
{
    private static readonly AccessTools.FieldRef<ZDOMan, HashSet<ZDOID>> Changed =
        AccessTools.FieldRefAccess<ZDOMan, HashSet<ZDOID>>("m_clientChangeQueue");

    private static readonly Action<ZDOMan, ZDOMan.ZDOPeer, List<ZDO>> AddForced =
        AccessTools.MethodDelegate<Action<ZDOMan, ZDOMan.ZDOPeer, List<ZDO>>>(
            AccessTools.Method(typeof(ZDOMan), "AddForceSendZdos"));

    private static readonly ShortList<ZDO> Few = new(new SameZdo());
    private static readonly List<ZDO> All = new();
    private static readonly List<ZDOID> Done = new();
    private static ServerView _view;

    /// <summary>Fills the list for the next packet. Expected outcome: false when the game shall do it.</summary>
    internal static bool TryFill(ZDOMan man, ZDOMan.ZDOPeer server, List<ZDO> waiting)
    {
        HashSet<ZDOID> changed = Changed(man);
        bool ours = LifecycleRules.IsAttached(NetworkingFeature.OwnChanges.State) && !ZNet.instance.IsServer() &&
                    changed.Count > ShortList<ZDO>.Many;
        if (ours)
        {
            if (_view == null || !_view.IsFor(server))
            {
                Few.End();
                _view = new ServerView(server);
            }

            if (!Few.Serves)
            {
                LookAtAll(man, changed);
            }

            Few.Take(_view.Owes, waiting);
            RecordOrder.Sort(man, waiting, ZNet.instance.GetReferencePosition(), server, false);
            AddForced(man, server, waiting);
        }
        else if (Few.Serves)
        {
            Few.End();
        }
        else
        {
            // the game's own way, as before
        }

        NetworkingFeature.OwnChanges.Counter.Count(ours);
        if (RuleLog.Due("ClientList.TryFill", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClientList.TryFill", RuleLog.DetailSeconds, $"ClientList.TryFill: {changed.Count} " +
                                                                       $"changed, {waiting.Count} for this packet, " +
                                                                       $"ours={ours}");
        }

        return ours;
    }

    /// <summary>A record of this PC changed.</summary>
    internal static void Heard(ZDOMan man, ZDOID id)
    {
        bool adds = Few.Serves;
        ZDO record = adds ? man.GetZDO(id) : null;
        if (record != null)
        {
            Few.Add(record);
        }

        if (RuleLog.Due("ClientList.Heard", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClientList.Heard", RuleLog.DetailSeconds, $"ClientList.Heard: {id}, adds={adds}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ClientList.Forget: served={Few.Serves}");
        Few.End();
        All.Clear();
        Done.Clear();
        _view = null;
    }

    // as the game does it, but only now and then: what is gone or told already leaves its list
    private static void LookAtAll(ZDOMan man, HashSet<ZDOID> changed)
    {
        All.Clear();
        Done.Clear();
        foreach (ZDOID id in changed)
        {
            ZDO record = man.GetZDO(id);
            if (record != null && _view.Owes(record))
            {
                All.Add(record);
            }
            else
            {
                Done.Add(id);
            }
        }

        Done.ForEach(id => changed.Remove(id));
        Few.Renew(All, _view, false);
        if (RuleLog.Due("ClientList.LookAtAll", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClientList.LookAtAll", RuleLog.DetailSeconds, $"ClientList.LookAtAll: {All.Count} wait, " +
                                                                         $"{Done.Count} are done");
        }

        All.Clear();
        Done.Clear();
    }

    private sealed class ServerView : IRecordView<ZDO>
    {
        private const float CellMetres = 16f;

        private readonly ZDOMan.ZDOPeer _server;

        internal ServerView(ZDOMan.ZDOPeer server)
        {
            _server = server;
            ModLog.Verbose($"ClientList.ServerView: the server knows {server.m_zdos.Count} record(s)");
        }

        public bool Owes(ZDO record)
        {
            return RuleLog.Decision("ClientList.Owes", record.IsValid() && _server.ShouldSend(record));
        }

        public uint ZoneOf(ZDO record)
        {
            return RuleLog.Decision("ClientList.ZoneOf", record.GetSectorIndex().Sector);
        }

        public bool IsSeenFromFar(ZDO record)
        {
            return RuleLog.Decision("ClientList.IsSeenFromFar", record.Distant);
        }

        public (SendClass Kind, float Value) Rank(ZDO record)
        {
            return RuleLog.Decision("ClientList.Rank",
                RecordOrder.Rank(record, ZNet.instance.GetReferencePosition(), _server, Time.time));
        }

        public (int East, int North) CellOf(ZDO record)
        {
            Vector3 place = record.GetPosition();
            return RuleLog.Decision("ClientList.CellOf",
                (Mathf.FloorToInt(place.x / CellMetres), Mathf.FloorToInt(place.z / CellMetres)));
        }

        public int Ring((int East, int North) cell)
        {
            Vector3 place = ZNet.instance.GetReferencePosition();
            float east = cell.East + 0.5f - place.x / CellMetres;
            float north = cell.North + 0.5f - place.z / CellMetres;
            return RuleLog.Decision("ClientList.Ring", (int)Mathf.Sqrt(east * east + north * north));
        }

        public bool GoesFirst(ZDO record)
        {
            return RuleLog.Decision("ClientList.GoesFirst",
                record.Type == ZDO.ObjectType.Terrain || Rank(record).Kind != SendClass.World);
        }

        // his own changes come from the game's list, never zone by zone
        public void Walk(uint zone, List<ZDO> all)
        {
            RuleLog.Verbose($"ClientList.Walk: zone {zone} is not looked at, {all.Count} record(s)");
        }

        internal bool IsFor(ZDOMan.ZDOPeer server)
        {
            return RuleLog.Decision("ClientList.IsFor", ReferenceEquals(server, _server));
        }
    }

    // the game uses its record objects again for other records, so nothing inside them may count
    private sealed class SameZdo : IEqualityComparer<ZDO>
    {
        public bool Equals(ZDO x, ZDO y)
        {
            return RuleLog.Decision("ClientList.Equals", ReferenceEquals(x, y));
        }

        public int GetHashCode(ZDO record)
        {
            return RuleLog.Decision("ClientList.GetHashCode",
                RuntimeHelpers.GetHashCode(record));
        }
    }
}
