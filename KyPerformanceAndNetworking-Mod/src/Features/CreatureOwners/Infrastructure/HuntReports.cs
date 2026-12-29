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
///     something to tell. The record only says that it hunts somebody. An owner without the mod tells nothing, but his
///     creature's blow against another player passes the server, and it names both.
/// </summary>
internal static class HuntReports
{
    internal const string Ability = "hunt-1";
    private const float Every = 2f;
    private const int Most = 200;

    private static readonly int Damage = "RPC_Damage".GetStableHashCode();
    private static readonly HuntMemory<ZDOID> Known = new();
    private static float _next;

    /// <summary>
    ///     The player it hunts. Expected outcome: nobody when that is not known, or old, or from an old owner.
    /// </summary>
    internal static long Of(ZDO record)
    {
        return RuleLog.Decision("HuntReports.Of",
            Known.Of(record.m_uid, record.GetOwner(), Time.realtimeSinceStartupAsDouble));
    }

    /// <summary>A message passes the server: is it the blow of a creature against a player?</summary>
    internal static void Passed(ZRoutedRpc.RoutedRPCData message)
    {
        ZDO victim = message.m_methodHash == Damage ? ZDOMan.instance.GetZDO(message.m_targetZDO) : null;
        ZDO attacker = IsPlayer(victim) ? AttackerOf(message.m_parameters) : null;
        bool counts = attacker != null && attacker.HasOwner() && !IsPlayer(attacker) &&
                      Known.Struck(attacker.m_uid, victim.GetOwner(), attacker.GetOwner(),
                          Time.realtimeSinceStartupAsDouble);
        if (RuleLog.Due("HuntReports.Passed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HuntReports.Passed", RuleLog.DetailSeconds, $"HuntReports.Passed: a blow counts={counts}");
        }
    }

    internal static void Round(float now)
    {
        if (now >= _next)
        {
            _next = now + Every;
            Tell(Look());
            Known.Tidy(Time.realtimeSinceStartupAsDouble);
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
            Known.Told(creature, package.ReadLong(), peer.m_uid, Time.realtimeSinceStartupAsDouble);
        }

        ModLog.Verbose($"HuntReports.Take: {peer.m_playerName}, {count} creature(s)");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"HuntReports.Forget: {Known.Count} known");
        Known.Clear();
        _next = 0f;
    }

    private static bool IsPlayer(ZDO record)
    {
        return RuleLog.Decision("HuntReports.IsPlayer",
            record != null && record.GetPrefab() == Game.instance.m_playerPrefab.name.GetStableHashCode());
    }

    // the message still goes on to the player, so it is left as it was
    private static ZDO AttackerOf(ZPackage parameters)
    {
        int start = parameters.GetPos();
        var hit = new HitData();
        parameters.SetPos(0);
        hit.Deserialize(ref parameters);
        parameters.SetPos(start);
        ZDO attacker = hit.m_attacker.IsNone() ? null : ZDOMan.instance.GetZDO(hit.m_attacker);
        return RuleLog.Decision("HuntReports.AttackerOf", attacker);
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
            hunts.ForEach(one => Known.Told(one.Creature, one.Player, ZDOMan.GetSessionID(),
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
}
