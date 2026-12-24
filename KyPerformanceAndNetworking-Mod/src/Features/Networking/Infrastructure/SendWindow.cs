// SendWindow.cs - How many bytes may be on their way to a player, from his connection's own figures (NET-03).

using System;
using System.Runtime.CompilerServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>How many bytes may be on their way to a player, from his connection's own figures (NET-03).</summary>
internal static class SendWindow
{
    private static ConditionalWeakTable<ZSteamSocket, LineEstimate> _lines = new();
    private static ZSteamSocket _lastSocket;
    private static int _lastReal;

    /// <summary>What the connection says about its waiting bytes, see <see cref="LineEstimate.Reported" />.</summary>
    internal static int Reported(ZSteamSocket socket, int real)
    {
        LineEstimate line = _lines.GetOrCreateValue(socket);
        double now = Time.realtimeSinceStartupAsDouble;
        if (line.IsDue(now))
        {
            socket.GetConnectionQuality(out float near, out float far, out int ping, out _, out _);
            int window = line.Read(now, ping, Math.Min(near, far));
            NetworkingFeature.Window.Counter.Count(window > SendRules.GameWindow);
        }

        _lastSocket = socket;
        _lastReal = real;
        int reported = line.Reported(real);
        if (RuleLog.Due("SendWindow.Reported", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.Reported", RuleLog.DetailSeconds,
                $"SendWindow.Reported: lowest ping={line.LowestPing}ms, real={real}B -> {reported}B");
        }

        return reported;
    }

    /// <summary>The bytes that really wait; for a connection we do not know, what it says itself.</summary>
    internal static int RealQueue(ISocket socket)
    {
        int said = socket.GetSendQueueSize();
        int real = ReferenceEquals(socket, _lastSocket) ? _lastReal : said;
        if (RuleLog.Due("SendWindow.RealQueue", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindow.RealQueue", RuleLog.DetailSeconds, $"SendWindow.RealQueue: said={said}B, " +
                $"real={real}B");
        }

        return real;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendWindow.Forget: last connection known={_lastSocket != null}");
        _lines = new ConditionalWeakTable<ZSteamSocket, LineEstimate>();
        _lastSocket = null;
    }
}
