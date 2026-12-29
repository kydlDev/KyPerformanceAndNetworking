// HandOver.cs - The steps with which a creature goes from one PC to another (OWN-04).

// kydl:read-only-observer - it changes who runs a creature; the game moves it the same way there.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>
///     The steps with which a creature goes from one PC to another (OWN-04). The server asks the owner; the owner says
///     no in the middle of a blow, or gives it away himself with his newest data and what it knows about the fight.
///     When the new owner does nothing with it, the server takes it back.
/// </summary>
internal static class HandOver
{
    internal const string Ability = "own-1";

    private const int Asks = 1;
    private const int Answers = 2;
    private const int Notes = 3;
    private const double WatchSeconds = 5d;
    private const double NotesSeconds = 3d;
    private const double AnswerSeconds = 1.5d;

    private static readonly Dictionary<ZDOID, (long From, long To, uint Data, double At)> Watched = new();
    private static readonly Dictionary<ZDOID, (ZPackage Notes, double At)> Waiting = new();

    private static readonly Dictionary<ZDOID, double> Asked = new();

    private static double Now => Time.realtimeSinceStartupAsDouble;

    private static long Self => ZDOMan.GetSessionID();

    /// <summary>A creature has another owner now: which one, and who had it before.</summary>
    internal static Action<ZDOID, long> Passed { get; set; }

    /// <summary>May the server move it at all? Without the mod on the owner's side only a calm creature.</summary>
    internal static bool CanAsk(ZDO record, long owner)
    {
        bool calm = !record.GetBool(ZDOVars.s_alert) && !record.GetBool(ZDOVars.s_haveTargetHash);
        bool waits = Asked.TryGetValue(record.m_uid, out double at) && Now - at < AnswerSeconds;
        bool can = !waits && !Watched.ContainsKey(record.m_uid);
        can = can && (owner == Self || calm || Talk.Has(ZNet.instance.GetPeer(owner), Ability));
        if (RuleLog.Due("HandOver.CanAsk", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HandOver.CanAsk", RuleLog.DetailSeconds, $"HandOver.CanAsk: {record.m_uid}, calm={calm}, " +
                                                                    $"returns {can}");
        }

        return can;
    }

    /// <summary>
    ///     The server wants another owner. Expected outcome: true when the creature has him now or was asked for.
    /// </summary>
    internal static bool Begin(ZDO record, long to, bool ownerIsSilent)
    {
        long from = record.GetOwner();
        ZNetPeer peer = ZNet.instance.GetPeer(from);
        bool begun = true;
        if (from == Self)
        {
            begun = Give(record, to, out ZPackage notes);
            if (begun)
            {
                Pass(record, from, to, notes);
            }
        }
        else if (!ownerIsSilent && Talk.Has(peer, Ability))
        {
            Asked[record.m_uid] = Now;
            Send(peer, Asks, record.m_uid, to, new ZPackage());
        }
        else
        {
            record.SetOwner(to);
            Pass(record, from, to, null);
        }

        ModLog.Verbose($"HandOver.Begin: {record.m_uid} from {from} to {to}, silent={ownerIsSilent}, {begun}");
        return begun;
    }

    private static void Answer(ZNetPeer peer, ZDO record, long to)
    {
        ZPackage notes = null;
        bool gives = record.IsOwner() && Give(record, to, out notes);
        Send(peer, Answers, record.m_uid, gives ? to : 0L, gives ? notes : new ZPackage());
        ModLog.Verbose($"HandOver.Answer: {record.m_uid} to {to}, gives={gives}");
    }

    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        int kind = package.ReadInt();
        ZDOID creature = package.ReadZDOID();
        long to = package.ReadLong();
        ZPackage notes = package.ReadPackage();
        ZDO record = ZDOMan.instance.GetZDO(creature);
        bool server = ZNet.instance.IsServer();
        if (record != null && kind == Asks && !server)
        {
            Answer(peer, record, to);
        }
        else if (record != null && kind == Answers && to != 0L && server)
        {
            Pass(record, peer.m_uid, to, notes);
        }
        else if (kind == Notes && !server)
        {
            Waiting[creature] = (notes, Now);
        }
        else
        {
            // the owner said no, or the creature is gone
        }

        ModLog.Verbose($"HandOver.Take: kind {kind} about {creature}, to {to}");
    }

    internal static void Round(float now)
    {
        foreach (KeyValuePair<ZDOID, (ZPackage Notes, double At)> one in Waiting.Count == 0
                     ? new List<KeyValuePair<ZDOID, (ZPackage Notes, double At)>>()
                     : Waiting.ToList())
        {
            TryRead(one.Key, one.Value.Notes, one.Value.At);
        }

        foreach (ZDOID creature in Watched.Where(one => Now - one.Value.At > WatchSeconds).Select(one => one.Key)
                     .ToList())
        {
            LookAfter(creature);
        }

        if (RuleLog.Due("HandOver.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HandOver.Round", RuleLog.DetailSeconds, $"HandOver.Round: at {now:0}s, {Waiting.Count} " +
                                                                   $"note(s), {Watched.Count} watched");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"HandOver.Forget: {Waiting.Count} note(s), {Watched.Count} watched");
        Waiting.Clear();
        Watched.Clear();
        Asked.Clear();
    }

    // only on the owner's PC: it alone knows what the creature is doing in this moment
    private static bool Give(ZDO record, long to, out ZPackage notes)
    {
        notes = null;
        GameObject body = ZNetScene.instance.FindInstance(record.m_uid);
        Character creature = body == null ? null : body.GetComponent<Character>();
        bool gives = creature != null && !creature.InAttack() && !creature.IsStaggering() && !creature.IsDead();
        gives = gives && !creature.IsAttached() && !creature.HaveRider() && !creature.IsTamed();
        gives = gives && FightNotes.TargetOf(creature) != Player.m_localPlayer;
        if (gives)
        {
            notes = FightNotes.Write(creature);
            record.SetOwner(to);
        }

        ModLog.Verbose($"HandOver.Give: {record.m_uid} to {to}, returns {gives}");
        return gives;
    }

    // the server hands the notes on and keeps an eye on the new owner
    private static void Pass(ZDO record, long from, long to, ZPackage notes)
    {
        Watched[record.m_uid] = (from, to, record.DataRevision, Now);
        Asked.Remove(record.m_uid);
        Passed?.Invoke(record.m_uid, from);
        ZNetPeer peer = ZNet.instance.GetPeer(to);
        if (notes != null && to == Self)
        {
            Waiting[record.m_uid] = (new ZPackage(notes.GetArray()), Now);
        }
        else if (notes != null && Talk.Has(peer, Ability))
        {
            Send(peer, Notes, record.m_uid, to, notes);
        }
        else
        {
            // nothing to tell, or he could not read it
        }

        CreatureOwnersFeature.Moves.Counter.Count(true);
        ModLog.Verbose($"HandOver.Pass: {record.m_uid} from {from} to {to}, notes={notes != null}");
    }

    // the notes can be faster than the news that the creature is ours
    private static void TryRead(ZDOID creature, ZPackage notes, double at)
    {
        ZDO record = ZDOMan.instance.GetZDO(creature);
        GameObject body = ZNetScene.instance.FindInstance(creature);
        bool ours = record != null && record.IsOwner() && body != null;
        if (ours || Now - at > NotesSeconds)
        {
            Waiting.Remove(creature);
        }

        if (ours)
        {
            FightNotes.Read(notes, body.GetComponent<Character>());
        }

        if (RuleLog.Due("HandOver.TryRead", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HandOver.TryRead", RuleLog.DetailSeconds, $"HandOver.TryRead: {creature}, ours={ours}");
        }
    }

    // a creature in a fight always has news; without any the new owner does not run it
    private static void LookAfter(ZDOID creature)
    {
        (long from, long to, uint data, _) = Watched[creature];
        Watched.Remove(creature);
        ZDO record = ZDOMan.instance.GetZDO(creature);
        bool idle = record != null && record.GetOwner() == to && record.DataRevision == data &&
                    record.GetBool(ZDOVars.s_alert);
        if (idle && (from == Self || ZNet.instance.GetPeer(from) != null))
        {
            record.SetOwner(from);
        }

        ModLog.Verbose($"HandOver.LookAfter: {creature}, taken back={idle}");
    }

    private static void Send(ZNetPeer peer, int kind, ZDOID creature, long to, ZPackage notes)
    {
        Talk.Send(peer, Ability, package =>
        {
            package.Write(kind);
            package.Write(creature);
            package.Write(to);
            package.Write(notes);
        });
        ModLog.Verbose($"HandOver.Send: kind {kind} about {creature} to {peer.m_playerName}");
    }
}
