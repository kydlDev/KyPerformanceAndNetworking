// PcReports.cs - Players with the mod tell the server how their game runs (OWN-01, OWN-09).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>Players with the mod tell the server how their game runs (OWN-01, OWN-09), every five seconds.</summary>
internal static class PcReports
{
    internal const string Ability = "pc-1";

    private const float Every = 5f;
    private const float PauseSeconds = 0.3f;
    private const float MostMs = 1000f;

    // the game sends a sign of life every second
    private const float SilentSeconds = 6f;
    private static readonly Dictionary<long, PcHealth> Known = new();
    private static float _average;
    private static float _next;
    private static int _pauses;

    /// <summary>Once per frame on every PC.</summary>
    internal static void Round(float now)
    {
        float frame = Time.unscaledDeltaTime;
        _average = Mathf.Lerp(_average, Mathf.Min(frame * 1000f, MostMs), 0.02f);
        _pauses += frame > PauseSeconds ? 1 : 0;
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
        _next = 0f;
        _pauses = 0;
    }

    private static void Tell()
    {
        ZNetPeer server = ZNet.instance.IsServer() ? null : ZNet.instance.GetServerPeer();
        if (ZNet.instance.IsServer())
        {
            HealthOf(ZDOMan.GetSessionID()).Report(Time.realtimeSinceStartupAsDouble, _average, _pauses);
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
