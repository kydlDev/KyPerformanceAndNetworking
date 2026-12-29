// FairDefence.cs - Blocks and dodges against creatures of other PCs count when the blow was dealt (OWN-12).

// kydl:read-only-observer - it judges the defence of the own player; no creature is changed.

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Blocks and dodges against creatures of other PCs count when the blow was dealt (OWN-12). Its message needs a
///     moment; the game judges your shield and your dodge when it arrives, so a block in time counts as a late one.
///     Never for blows of players.
/// </summary>
internal static class FairDefence
{
    private static double _dodgedAt = double.NegativeInfinity;

    /// <summary>Seconds the blow that is judged now was on its way; 0 outside of a blow.</summary>
    internal static float Delay { get; private set; }

    /// <summary>A blow arrives; what the game asks until <see cref="Judged" /> is about it.</summary>
    internal static void Arrives(Character victim, HitData hit)
    {
        Character attacker = victim == Player.m_localPlayer ? hit.GetAttacker() : null;
        bool creature = attacker != null && !attacker.IsPlayer();
        ZDO record = creature ? ZDOMan.instance.GetZDO(attacker.GetZDOID()) : null;
        Delay = record == null ? 0f : LateHit.Delay(true, !record.IsOwner(), WayTo(record.GetOwner()));
        PlayUnits.Defence.Counter.Count(Delay > 0f);
        if (RuleLog.Due("FairDefence.Arrives", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FairDefence.Arrives", RuleLog.DetailSeconds, $"FairDefence.Arrives: {Delay:0.000}s");
        }
    }

    internal static void Judged()
    {
        if (RuleLog.Due("FairDefence.Judged", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FairDefence.Judged", RuleLog.DetailSeconds, $"FairDefence.Judged: {Delay:0.000}s");
        }

        Delay = 0f;
    }

    /// <summary>Did the dodge of the own player end while the blow was on its way?</summary>
    internal static bool WasDodged()
    {
        return RuleLog.Decision("FairDefence.WasDodged",
            LateHit.WasDodged(Time.timeAsDouble - _dodgedAt, Delay));
    }

    // remembers the last moment in which nothing could hit him
    internal static void Round(float now)
    {
        if (Player.m_localPlayer != null && Player.m_localPlayer.IsDodgeInvincible())
        {
            _dodgedAt = Time.timeAsDouble;
        }

        if (RuleLog.Due("FairDefence.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FairDefence.Round", RuleLog.DetailSeconds, $"FairDefence.Round: at {now:0}s, last dodge " +
                                                                      $"at {_dodgedAt:0.0}s");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FairDefence.Forget: last dodge at {_dodgedAt:0.0}s");
        _dodgedAt = double.NegativeInfinity;
        Delay = 0f;
    }

    // a player who hosts hears the owner directly, everybody else over the server
    private static double WayTo(long owner)
    {
        ZNetPeer peer = ZNet.instance.IsServer() ? ZNet.instance.GetPeer(owner) : ZNet.instance.GetServerPeer();
        return RuleLog.Decision("FairDefence.WayTo", peer == null ? 0d : Math.Max(0d, PcReports.DelayOf(peer)));
    }
}
