// MessageGuard.cs - A side that sends too much or too large is not listened to for the rest of the second (NET-19).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>A side that sends too much or too large is not listened to for the rest of the second (NET-19).</summary>
internal sealed class MessageGuard<TPeer>
{
    /// <summary>The largest message of ours, in bytes.</summary>
    internal const int Largest = 65536;

    /// <summary>Messages of ours per second and side.</summary>
    internal const int PerSecond = 500;

    private readonly Dictionary<TPeer, (double Second, int Count)> _seen = new();

    /// <summary>Expected outcome: true when the message may be read.</summary>
    internal bool Allows(TPeer peer, int bytes, double now)
    {
        bool sameSecond = _seen.TryGetValue(peer, out (double Second, int Count) seen) && now - seen.Second < 1d;
        seen = sameSecond ? (seen.Second, seen.Count + 1) : (now, 1);
        _seen[peer] = seen;
        bool allowed = bytes <= Largest && seen.Count <= PerSecond;
        if (RuleLog.Due("MessageGuard.Allows", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MessageGuard.Allows", RuleLog.DetailSeconds,
                $"MessageGuard.Allows: {bytes} bytes, number {seen.Count}, returns {allowed}");
        }

        return allowed;
    }

    internal void Left(TPeer peer)
    {
        bool known = _seen.Remove(peer);
        RuleLog.Verbose($"MessageGuard.Left: known={known}");
    }
}
