// ServerEdits.cs - What the server changes on an object of a player stays changed (NET-23).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     What the server changes on an object of a player stays changed (NET-23). In the game the player's next message
///     brings the old value back, or both sides keep their own. A player with this mod is asked to make the change
///     himself, so nothing can cross. For everybody else the server puts the value in again until he must know it.
/// </summary>
internal static class ServerEdits
{
    internal const string Ability = "edit-1";
    private const float RoundSeconds = 0.1f;

    private static readonly HeldEdits<ZDOID> Edits = new();
    private static readonly Echoes<ZRpc> Signs = new();
    private static readonly Dictionary<ZDOID, long> Asked = new();

    private static readonly Action<ZRpc, ZPackage> SendPackage =
        AccessTools.MethodDelegate<Action<ZRpc, ZPackage>>(AccessTools.Method(typeof(ZRpc), "SendPackage"));

    private static bool _writing;
    private static float _nextRound;

    private static double Now => Time.realtimeSinceStartupAsDouble;

    /// <summary>
    ///     Before a value is written on this PC. Nearly always the object is this PC's own, so that is asked first and
    ///     costs nothing.
    /// </summary>
    internal static void Look<T>(ZDO record, byte kind, int hash, T value)
    {
        if (!record.IsOwner() && record.HasOwner() && !_writing && IsServerWithPlayers())
        {
            Note(record, (kind, hash), value);
        }

        if (RuleLog.Due("ServerEdits.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerEdits.Look", RuleLog.DetailSeconds, $"ServerEdits.Look: {hash}, held={Edits.Count}");
        }
    }

    internal static bool Holds(ZDO record)
    {
        return RuleLog.Decision("ServerEdits.Holds", Edits.Holds(record.m_uid));
    }

    /// <summary>
    ///     The owner's version is in the record now. Expected outcome: how far above both versions the next number must
    ///     be; 0 when nothing had to be put back.
    /// </summary>
    internal static uint PutBack(ZDO record)
    {
        IReadOnlyList<((byte Kind, int Hash) Field, object Value)> back =
            Edits.Judge(record.m_uid, field => RecordFields.Read(record, field));
        _writing = true;
        try
        {
            back.Do(one => RecordFields.Write(record, one.Field, one.Value));
        }
        finally
        {
            _writing = false;
        }

        // a player with the mod makes the change himself: his own next version has it, and ours must not overtake him
        bool jump = back.Count > 0 && !Talk.Has(ZNet.instance.GetPeer(record.GetOwner()), Ability);
        uint step = jump ? Edits.Step(record.m_uid) : 0u;
        NetworkingFeature.Edits.Counter.Count(back.Count > 0);
        ModLog.Verbose($"ServerEdits.PutBack: {record.m_uid}, {back.Count} value(s), returns {step}");
        return step;
    }

    /// <summary>Ten times a second: tell new owners, and let go of what the owner knows.</summary>
    internal static void Round(float now)
    {
        bool due = now >= _nextRound || now < _nextRound - RoundSeconds;
        if (due && Edits.Count > 0)
        {
            _nextRound = now + RoundSeconds;
            Edits.Expire(Now);
            Edits.All().Do(Serve);
        }

        if (RuleLog.Due("ServerEdits.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerEdits.Round", RuleLog.DetailSeconds,
                $"ServerEdits.Round: at {now:0}s, {Edits.Count} record(s) held");
        }
    }

    /// <summary>The server asks this PC to change a value of an object it takes care of.</summary>
    internal static void Take(ZNetPeer server, ZPackage package)
    {
        ZDOID id = package.ReadZDOID();
        ((byte Kind, int Hash) field, object value) = RecordFields.Unpack(package);
        ZDO record = ZDOMan.instance.GetZDO(id);
        bool ours = !ZNet.instance.IsServer() && record != null && record.IsOwner();
        if (ours)
        {
            RecordFields.Write(record, field, value);
        }

        ModLog.Verbose($"ServerEdits.Take: {id} for {server.m_uid}, done={ours}");
    }

    /// <summary>The game's own sign of life went out: its timer starts at zero in that moment only.</summary>
    internal static void PingSent(ZRpc side)
    {
        Signs.Sent(side);

        if (RuleLog.Due("ServerEdits.PingSent", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerEdits.PingSent", RuleLog.DetailSeconds, $"ServerEdits.PingSent: known={side != null}");
        }
    }

    internal static void PingBack(ZRpc side)
    {
        Signs.Back(side);

        if (RuleLog.Due("ServerEdits.PingBack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerEdits.PingBack", RuleLog.DetailSeconds, $"ServerEdits.PingBack: known={side != null}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ServerEdits.Forget: {Edits.Count} record(s)");
        Edits.Clear();
        Signs.Clear();
        Asked.Clear();
        _writing = false;
    }

    private static void Note(ZDO record, (byte Kind, int Hash) field, object value)
    {
        object before = RecordFields.Read(record, field);
        bool changes = !Equals(before, value);
        if (changes && Edits.Note(record.m_uid, field, before, value, Now))
        {
            Asked.Remove(record.m_uid);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ServerEdits.Note: {record.m_uid} field {field.Kind}/{field.Hash}, changes={changes}");
        }
    }

    private static void Serve(ZDOID id)
    {
        ZDO record = ZDOMan.instance.GetZDO(id);
        ZNetPeer owner = record == null || record.IsOwner() ? null : ZNet.instance.GetPeer(record.GetOwner());
        if (owner == null)
        {
            Edits.Release(id);
            Asked.Remove(id);
        }
        else if (!Asked.TryGetValue(id, out long asked) || asked != owner.m_uid)
        {
            Ask(id, owner);
        }
        else
        {
            Wait(record, owner);
        }

        if (RuleLog.Due("ServerEdits.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerEdits.Serve", RuleLog.DetailSeconds, $"ServerEdits.Serve: {id}, owner={owner?.m_uid}");
        }
    }

    // one message per value, and at once a sign of life: its answer proves that the player has done it
    private static void Ask(ZDOID id, ZNetPeer owner)
    {
        Asked[id] = owner.m_uid;
        bool direct = Talk.Has(owner, Ability);
        if (direct)
        {
            Edits.Of(id).Do(one => Talk.Send(owner, Ability, package =>
            {
                package.Write(id);
                RecordFields.Pack(package, one.Field, one.Value);
            }));
            Edits.Sent(id, AskForSign(owner.m_rpc));
        }

        ModLog.Verbose($"ServerEdits.Ask: {id}, {owner.m_playerName} does it himself={direct}");
    }

    private static void Wait(ZDO record, ZNetPeer owner)
    {
        long? ticket = Edits.Ticket(record.m_uid);
        bool sent = ticket == null && WasSent(record, owner);
        if (sent)
        {
            Edits.Sent(record.m_uid, AskForSign(owner.m_rpc));
        }
        else if (ticket != null && Signs.IsBack(owner.m_rpc, ticket.Value))
        {
            Finish(record, owner);
        }
        else
        {
            // the sign is still on its way
        }

        if (RuleLog.Due("ServerEdits.Wait", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerEdits.Wait", RuleLog.DetailSeconds,
                $"ServerEdits.Wait: {record.m_uid}, ticket={ticket}, sent now={sent}");
        }
    }

    // a player with the mod has done it himself; anybody else gets the record a second time to be sure
    private static void Finish(ZDO record, ZNetPeer owner)
    {
        bool again = !Talk.Has(owner, Ability) && Edits.OnceMore(record.m_uid);
        if (again)
        {
            record.DataRevision++;
            // the send list only looks at records that say that they changed
            ZDOMan.instance.SetDirtySector(record);
        }
        else
        {
            Edits.Release(record.m_uid);
            Asked.Remove(record.m_uid);
        }

        ModLog.Verbose($"ServerEdits.Finish: {record.m_uid}, once more={again}");
    }

    private static bool WasSent(ZDO record, ZNetPeer owner)
    {
        ZDOMan.ZDOPeer peer = GamePost.PeerOf(owner.m_uid);
        bool sent = peer != null && peer.m_zdos.TryGetValue(record.m_uid, out ZDOMan.ZDOPeer.PeerZDOInfo info) &&
                    info.m_dataRevision >= record.DataRevision;
        if (RuleLog.Due("ServerEdits.WasSent", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerEdits.WasSent", RuleLog.DetailSeconds, $"ServerEdits.WasSent: returns {sent}");
        }

        return sent;
    }

    // the same bytes as the game's own sign of life; every version of the game answers them
    private static long AskForSign(ZRpc side)
    {
        var package = new ZPackage();
        package.Write(0);
        package.Write(true);
        SendPackage(side, package);
        long number = Signs.Sent(side);
        ModLog.Verbose($"ServerEdits.AskForSign: returns {number}");
        return number;
    }

    private static bool IsServerWithPlayers()
    {
        bool result = ZNet.instance != null && ZNet.instance.IsServer() && ZNet.instance.GetPeers().Any();
        return RuleLog.Decision("ServerEdits.IsServerWithPlayers", result);
    }
}
