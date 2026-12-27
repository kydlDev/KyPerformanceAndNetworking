// SendWindow.cs - How many bytes may be on their way to a player, from his connection's own figures (NET-03).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>How many bytes may be on their way to a player, from his connection's own figures (NET-03).</summary>
internal static class SendWindow
{
    private static readonly Dictionary<ZSteamSocket, LineEstimate> Lines = new();
    private static ZSteamSocket _lastSocket;
    private static int _lastReal;

    /// <summary>So much larger than the game's own the packet may be that is made now; 0 for all others.</summary>
    internal static int Extra { get; set; }

    /// <summary>What the connection says about its waiting bytes, see <see cref="LineEstimate.Reported" />.</summary>
    internal static int Reported(ZSteamSocket socket, int real)
    {
        if (!Lines.TryGetValue(socket, out LineEstimate line))
        {
            line = new LineEstimate();
            Lines[socket] = line;
        }

        double now = Time.realtimeSinceStartupAsDouble;
        if (line.IsDue(now) && socket.IsConnected())
        {
            if (!line.RoomAsked)
            {
                line.RoomAsked = true;
                line.Largest = SteamCalls.GiveRoom(socket) ? SendRules.LargestWindow : SendRules.SteamWindow;
            }

            SteamCalls.Read(socket, line, now);
            NetworkingFeature.Window.Counter.Count(line.Window > SendRules.GameWindow);
        }

        _lastSocket = socket;
        _lastReal = real;
        int reported = line.Reported(real, Extra);
        if (RuleLog.Due("SendWindow.Reported", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.Reported", RuleLog.DetailSeconds,
                $"SendWindow.Reported: lowest ping={line.LowestPing}ms, real={real}B -> {reported}B");
        }

        return reported;
    }

    /// <summary>He is behind a loading screen, see <see cref="LineEstimate.Hurry" />.</summary>
    internal static void Hurry(ISocket socket)
    {
        // the first question makes the notes about a new connection
        int queue = socket.GetSendQueueSize();
        LineEstimate line = LineOf(socket);
        line?.Hurry();
        ModLog.Verbose($"SendWindow.Hurry: {queue} B on their way, window {line?.Window} B");
    }

    /// <summary>What is known about a player's connection. Expected outcome: null for one without readings.</summary>
    internal static LineEstimate LineOf(ISocket socket)
    {
        ZSteamSocket steam = SteamLine.Of(socket);
        LineEstimate line = steam != null && Lines.TryGetValue(steam, out LineEstimate known) ? known : null;
        if (RuleLog.Due("SendWindow.LineOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.LineOf", RuleLog.DetailSeconds, $"SendWindow.LineOf: known={line != null}");
        }

        return line;
    }

    /// <summary>The bytes that really wait; for a connection we do not know, what it says itself.</summary>
    internal static int RealQueue(ISocket socket)
    {
        int said = socket.GetSendQueueSize();
        ZSteamSocket steam = SteamLine.Of(socket);
        int real = steam != null && ReferenceEquals(steam, _lastSocket) ? _lastReal : said;
        if (RuleLog.Due("SendWindow.RealQueue", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.RealQueue", RuleLog.DetailSeconds, $"SendWindow.RealQueue: said={said}B, " +
                                                                         $"real={real}B");
        }

        return real;
    }

    /// <summary>All connections with readings; the ones that ended are forgotten first.</summary>
    internal static IReadOnlyCollection<KeyValuePair<ZSteamSocket, LineEstimate>> Open()
    {
        foreach (ZSteamSocket ended in Lines.Keys.Where(socket => !socket.IsConnected()).ToList())
        {
            Lines.Remove(ended);
        }

        if (RuleLog.Due("SendWindow.Open", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.Open", RuleLog.DetailSeconds, $"SendWindow.Open: returns {Lines.Count}");
        }

        return Lines;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendWindow.Forget: {Lines.Count} connection(s)");
        UploadRates.Forget();
        Lines.Clear();
        _lastSocket = null;
    }
}
