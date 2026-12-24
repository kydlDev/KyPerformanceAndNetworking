// UploadRates.cs - Shares the upload between the players by need (NET-04).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Shares the upload between the players by need (NET-04).</summary>
internal static class UploadRates
{
    private const double BytesPerKilobyte = 1024d;

    private static readonly UploadShare Upload = new();
    private static double _next;

    /// <summary>What all players together may use, in bytes per second, as the settings say.</summary>
    internal static double Limit => ModSettings.UploadLimit.Value * BytesPerKilobyte;

    internal static void Tick()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        bool due = now >= _next;
        if (due)
        {
            _next = now + LineEstimate.ReadSeconds;
            Share(now);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("UploadRates.Tick", RuleLog.StatusSeconds))
        {
            ModLog.Every("UploadRates.Tick", RuleLog.StatusSeconds,
                $"UploadRates.Tick: due={due}, total={Upload.Total:0}B/s of {Limit:0}");
        }
    }

    /// <summary>Bytes per second one player may use; an even part for a connection without readings.</summary>
    internal static double ShareOf(ISocket socket, int players)
    {
        LineEstimate line = SendWindow.LineOf(socket);
        double share = line != null && line.Share > 0d ? line.Share : Limit / Math.Max(1, players);
        if (RuleLog.Due("UploadRates.ShareOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UploadRates.ShareOf", RuleLog.DetailSeconds, $"UploadRates.ShareOf: returns {share:0}B/s");
        }

        return share;
    }

    /// <summary>Every player gets an even part again.</summary>
    internal static void Forget()
    {
        IReadOnlyCollection<KeyValuePair<ZSteamSocket, LineEstimate>> lines = SendWindow.Open();
        ModLog.Verbose($"UploadRates.Forget: {lines.Count} connection(s)");
        foreach (KeyValuePair<ZSteamSocket, LineEstimate> line in lines)
        {
            line.Value.Share = 0d;
        }

        Upload.Clear();
        _next = 0d;
    }

    private static void Share(double now)
    {
        IReadOnlyCollection<KeyValuePair<ZSteamSocket, LineEstimate>> lines = SendWindow.Open();
        double total = Upload.Look(now, Limit, lines.Count, lines.Count(line => line.Value.Trouble),
            lines.Sum(line => line.Value.Sending));

        // a connection without readings (crossplay) keeps its even part
        int players = Math.Max(lines.Count, ZNet.instance.GetPeers().Count);
        (double idle, double waiting) = UploadShare.Divide(total, players, lines.Count(line => line.Value.Wanted));
        foreach (KeyValuePair<ZSteamSocket, LineEstimate> line in lines)
        {
            line.Value.Share = line.Value.Wanted ? waiting : idle;
            NetworkingFeature.Upload.Counter.Count(line.Value.Wanted);
        }

        if (RuleLog.Due("UploadRates.Share", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UploadRates.Share", RuleLog.DetailSeconds,
                $"UploadRates.Share: {lines.Count} line(s) of {players} player(s), total={total:0}B/s");
        }
    }
}
