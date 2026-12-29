// PcReports.cs - Players with the mod tell the server how their game runs (OWN-01, OWN-09).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>
///     Players with the mod tell the server how their game runs (OWN-01, OWN-09), every five seconds. For the others
///     the server watches their signs of life, so it works when only the server has the mod.
/// </summary>
internal static class PcReports
{
    private const double UnknownDelay = 80d;
    private const float NewShare = 0.02f;
    internal const string Ability = "pc-1";

    private const float Every = 5f;
    private const float PauseSeconds = 0.3f;
    private const float MostMs = 1000f;

    // the game sends a sign of life every second
    private const float SilentSeconds = 6f;
    private static readonly Dictionary<long, PcHealth> Known = new();
    private static readonly PingGaps Gaps = new();
    private static float _average;
    private static float _next;
    private static int _pauses;

    /// <summary>Once per frame on every PC.</summary>
    internal static void Round(float now)
    {
        float frame = Time.unscaledDeltaTime;
        _average = Mathf.Lerp(_average, Mathf.Min(frame * Units.MsPerSecond, MostMs), NewShare);
        _pauses += frame > PauseSeconds ? 1 : 0;
        if (ZNet.instance.IsServer())
        {
            Watch(frame);
        }

        if (now >= _next)
        {
            _next = now + Every;
            Tell();
            _pauses = 0;
        }

        if (RuleLog.Due("PcReports.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PcReports.Round", RuleLog.DetailSeconds, $"PcReports.Round: usual frame {_average:0}ms, " +
                                                                    $"{_pauses} pause(s)");
        }
    }

    /// <summary>The server hears it.</summary>
    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        float frame = Mathf.Clamp(package.ReadSingle(), 0f, MostMs);
        int pauses = Mathf.Clamp(package.ReadInt(), 0, 100);
        HealthOf(peer.m_uid).Report(Time.realtimeSinceStartupAsDouble, frame, pauses);
        ModLog.Verbose($"PcReports.Take: {peer.m_playerName}, {frame:0}ms, {pauses} pause(s)");
    }

    /// <summary>His delay to the server and back, in milliseconds.</summary>
    internal static double DelayOf(ZNetPeer peer)
    {
        LineEstimate line = SendWindow.LineOf(peer.m_socket);
        double delay = line == null || line.LowestPing is < 0 or > 5000 ? UnknownDelay : line.LowestPing;
        if (RuleLog.Due("PcReports.DelayOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PcReports.DelayOf", RuleLog.DetailSeconds, $"PcReports.DelayOf: {peer.m_playerName}, " +
                                                                        $"returns {delay:0}ms");
        }

        return delay;
    }

    /// <summary>Who does not report counts as average: no penalty, and no bonus either.</summary>
    internal static PcHealth HealthOf(long player)
    {
        if (!Known.TryGetValue(player, out PcHealth health))
        {
            Known[player] = health = new PcHealth(Time.realtimeSinceStartupAsDouble);
        }

        if (RuleLog.Due("PcReports.HealthOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PcReports.HealthOf", RuleLog.DetailSeconds, $"PcReports.HealthOf: {player}, " +
                                                                       $"struggles={health.Struggles}");
        }

        return health;
    }

    internal static bool IsSilent(ZNetPeer peer)
    {
        return RuleLog.Decision("PcReports.IsSilent", peer.m_rpc.GetTimeSinceLastPing() > SilentSeconds);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PcReports.Forget: {Known.Count} player(s)");
        Known.Clear();
        Gaps.Clear();
        _next = 0f;
        _pauses = 0;
    }

    // players who cannot tell it themselves
    private static List<ZNetPeer> Others()
    {
        return RuleLog.Decision("PcReports.Others", ZNet.instance.GetPeers()
            .Where(peer => peer.IsReady() && !Talk.Has(peer, Ability)).ToList());
    }

    private static void Watch(float frame)
    {
        foreach (ZNetPeer peer in Others())
        {
            Gaps.See(peer.m_uid, peer.m_rpc.GetTimeSinceLastPing(), frame);
        }

        if (RuleLog.Due("PcReports.Watch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PcReports.Watch", RuleLog.DetailSeconds, $"PcReports.Watch: frame " +
                                                                    $"{frame * Units.MsPerSecond:0}ms");
        }
    }

    private static void Tell()
    {
        ZNetPeer server = ZNet.instance.IsServer() ? null : ZNet.instance.GetServerPeer();
        if (ZNet.instance.IsServer())
        {
            HealthOf(ZDOMan.GetSessionID()).Report(Time.realtimeSinceStartupAsDouble, _average, _pauses);
            foreach (ZNetPeer peer in Others())
            {
                // how long his frames are nobody knows, so they count as usual
                HealthOf(peer.m_uid).Report(Time.realtimeSinceStartupAsDouble, 0d, Gaps.Take(peer.m_uid));
            }
        }
        else if (Talk.Has(server, Ability))
        {
            Talk.Send(server, Ability, package =>
            {
                package.Write(_average);
                package.Write(_pauses);
            });
        }
        else
        {
            // the server does not have the mod
        }

        if (RuleLog.Due("PcReports.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PcReports.Tell", RuleLog.DetailSeconds, $"PcReports.Tell: usual frame {_average:0}ms, " +
                                                                   $"{_pauses} pause(s)");
        }
    }
}
