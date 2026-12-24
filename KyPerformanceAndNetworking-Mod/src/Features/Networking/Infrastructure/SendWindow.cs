// SendWindow.cs - How many bytes may be on their way to a player, from his connection's own figures (NET-03).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>How many bytes may be on their way to a player, from his connection's own figures (NET-03).</summary>
internal static class SendWindow
{
    private const float ReadSeconds = 0.25f;

    // the lowest delay is measured again after this time, because a line can change
    private const float LowestSeconds = 30f;
    private static readonly Dictionary<ZNetPeer, Line> Lines = new();

    /// <summary>
    ///     Called from inside ZDOMan.SendZDOs in place of the game's fixed number. Expected outcome: the game's own
    ///     number for a crossplay player, for a connection another mod has wrapped, and after an error.
    /// </summary>
    internal static int For(ZDOMan.ZDOPeer peer)
    {
        int window = SendRules.GameWindow;
        try
        {
            window = peer.m_peer.m_socket is ZSteamSocket socket ? Read(peer.m_peer, socket) : window;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SendWindow.For: uses the game's {window} bytes - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Window, ex);
        }

        if (RuleLog.Due("SendWindow.For", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.For", RuleLog.DetailSeconds, $"SendWindow.For: returns {window}B");
        }

        return window;
    }

    /// <summary>
    ///     The second place in ZDOMan.SendZDOs: up to where one turn may fill the line. A turn never adds more than the
    ///     game's own batch, so a hit or a message never waits behind one large block.
    /// </summary>
    internal static int BatchEnd(ZDOMan.ZDOPeer peer)
    {
        int end = Math.Min(For(peer), peer.m_peer.m_socket.GetSendQueueSize() + SendRules.GameWindow);
        if (RuleLog.Due("SendWindow.BatchEnd", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.BatchEnd", RuleLog.DetailSeconds, $"SendWindow.BatchEnd: returns {end}B");
        }

        return end;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendWindow.Forget: {Lines.Count} connection(s)");
        Lines.Clear();
    }

    private static int Read(ZNetPeer peer, ISocket socket)
    {
        float now = Time.realtimeSinceStartup;
        if (!Lines.TryGetValue(peer, out Line line))
        {
            line = new Line();
            Lines[peer] = line;
        }

        if (now >= line.ReadAt)
        {
            socket.GetConnectionQuality(out float near, out float far, out int ping, out _, out _);
            bool again = now >= line.LowestUntil || ping < line.LowestPing;
            line.LowestPing = again ? ping : line.LowestPing;
            line.LowestUntil = again ? now + LowestSeconds : line.LowestUntil;
            line.ReadAt = now + ReadSeconds;
            line.Window = SendRules.Window(ping, line.LowestPing, Math.Min(near, far));
            NetworkingFeature.Window.Counter.Count(line.Window > SendRules.GameWindow);
        }

        if (RuleLog.Due("SendWindow.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.Read", RuleLog.DetailSeconds,
                $"SendWindow.Read: lowest ping={line.LowestPing}ms, returns {line.Window}B");
        }

        return line.Window;
    }

    private sealed class Line
    {
        internal float ReadAt { get; set; }

        internal float LowestUntil { get; set; }

        internal int LowestPing { get; set; }

        internal int Window { get; set; } = SendRules.GameWindow;
    }
}
