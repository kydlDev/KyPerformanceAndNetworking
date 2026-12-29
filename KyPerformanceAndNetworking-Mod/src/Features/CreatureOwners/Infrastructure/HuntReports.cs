// HuntReports.cs - The owner of a creature tells the server which player it hunts (OWN-01).

// kydl:read-only-observer - it reads whom a creature hunts; the creature itself does not change.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>
///     The owner of a creature tells the server which player it hunts (OWN-01), every two seconds while there is
///     something to tell. The record only says that it hunts somebody.
/// </summary>
internal static class HuntReports
{
    internal const string Ability = "hunt-1";
    private const float Every = 2f;
    private const int Most = 200;

    // a report later than that is not about this fight any more
    private const double ValidSeconds = 5d;

    private static readonly Dictionary<ZDOID, (long Player, long Owner, double At)> Known = new();
    private static float _next;

    /// <summary>
    ///     The player it hunts. Expected outcome: nobody when that is not known, or old, or from an old owner.
    /// </summary>
    internal static long Of(ZDO record)
    {
        bool known = Known.TryGetValue(record.m_uid, out (long Player, long Owner, double At) one) &&
                     one.Owner == record.GetOwner() && Time.realtimeSinceStartupAsDouble - one.At < ValidSeconds;
        return RuleLog.Decision("HuntReports.Of", known ? one.Player : HuntedFirst.Nobody);
    }

    internal static void Round(float now)
    {
        if (now >= _next)
        {
            _next = now + Every;
            Tell(Look());
            Tidy();
        }

        if (RuleLog.Due("HuntReports.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HuntReports.Round", RuleLog.DetailSeconds, $"HuntReports.Round: {Known.Count} known");
        }
    }

    /// <summary>The server hears it. A player can only speak about creatures that are his.</summary>
    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        int count = Mathf.Clamp(package.ReadInt(), 0, Most);
        for (int i = 0; i < count; i++)
        {
            ZDOID creature = package.ReadZDOID();
            Known[creature] = (package.ReadLong(), peer.m_uid, Time.realtimeSinceStartupAsDouble);
        }

        ModLog.Verbose($"HuntReports.Take: {peer.m_playerName}, {count} creature(s)");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"HuntReports.Forget: {Known.Count} known");
        Known.Clear();
        _next = 0f;
    }

    // the creatures this PC runs that hunt a player
    private static List<(ZDOID Creature, long Player)> Look()
    {
        var hunts = Character.GetAllCharacters().Where(one => !one.IsPlayer() && one.IsOwner())
            .Select(one => (one.GetZDOID(), Player: PlayerOf(FightNotes.TargetOf(one))))
            .Where(one => one.Player != HuntedFirst.Nobody).Take(Most).ToList();
        return RuleLog.Decision("HuntReports.Look", hunts);
    }

    private static long PlayerOf(Character target)
    {
        ZDO record = target is Player ? ZDOMan.instance.GetZDO(target.GetZDOID()) : null;
        return RuleLog.Decision("HuntReports.PlayerOf", record == null ? HuntedFirst.Nobody : record.GetOwner());
    }

    private static void Tell(List<(ZDOID Creature, long Player)> hunts)
    {
        ZNetPeer server = ZNet.instance.IsServer() ? null : ZNet.instance.GetServerPeer();
        if (ZNet.instance.IsServer())
        {
            hunts.ForEach(one => Known[one.Creature] = (one.Player, ZDOMan.GetSessionID(),
                Time.realtimeSinceStartupAsDouble));
        }
        else if (hunts.Count > 0 && Talk.Has(server, Ability))
        {
            Talk.Send(server, Ability, package =>
            {
                package.Write(hunts.Count);
                hunts.ForEach(one =>
                {
                    package.Write(one.Creature);
                    package.Write(one.Player);
                });
            });
        }
        else
        {
            // nothing hunts anybody, or the server does not have the mod
        }

        if (RuleLog.Due("HuntReports.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HuntReports.Tell", RuleLog.DetailSeconds, $"HuntReports.Tell: {hunts.Count} hunt(s)");
        }
    }

    private static void Tidy()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        var old = Known.Where(one => now - one.Value.At > ValidSeconds).Select(one => one.Key).ToList();
        old.ForEach(creature => Known.Remove(creature));
        if (RuleLog.Due("HuntReports.Tidy", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HuntReports.Tidy", RuleLog.DetailSeconds, $"HuntReports.Tidy: {old.Count} forgotten");
        }
    }
}
