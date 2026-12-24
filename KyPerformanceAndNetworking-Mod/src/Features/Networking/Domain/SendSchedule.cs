// SendSchedule.cs - Whose turn it is to be sent data: every player has a due time of his own (NET-01).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Whose turn it is to be sent data (NET-01). Every player has a due time of his own, so the pace does not fall
///     with the number of players. Turns that were missed are not made up for: after a pause they would all come at
///     once.
/// </summary>
/// <typeparam name="TPeer">The game's object for one connected player.</typeparam>
internal sealed class SendSchedule<TPeer>
    where TPeer : class
{
    internal const int Nobody = -1;
    private const double Half = 0.5d;
    private readonly Dictionary<TPeer, double> _due = new();

    internal int Count => _due.Count;

    /// <summary>
    ///     The player who has waited longest past his due time. Expected outcome: his place in the list, or Nobody. A
    ///     new player is due at once.
    /// </summary>
    internal int Next(IReadOnlyList<TPeer> peers, double now)
    {
        int next = Nobody;
        double earliest = now;
        for (int i = 0; i < peers.Count; i++)
        {
            double due = _due.TryGetValue(peers[i], out double known) ? known : double.MinValue;
            if (due <= earliest)
            {
                next = i;
                earliest = due;
            }
        }

        if (RuleLog.Due("SendSchedule.Next", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendSchedule.Next", RuleLog.DetailSeconds,
                $"SendSchedule.Next: peers={peers.Count}, returns {next}");
        }

        return next;
    }

    /// <summary>The player had his turn. Expected outcome: the time of his next one.</summary>
    internal double Served(TPeer peer, double now, double interval)
    {
        double before = _due.TryGetValue(peer, out double known) ? known : now;
        double next = System.Math.Max(before + interval, now + interval * Half);
        _due[peer] = next;
        if (RuleLog.Due("SendSchedule.Served", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendSchedule.Served", RuleLog.DetailSeconds,
                $"SendSchedule.Served: interval={interval * 1000d:0}ms, next in {(next - now) * 1000d:0}ms");
        }

        return next;
    }

    /// <summary>Forgets players who left. Expected outcome: how many are still known.</summary>
    internal int KeepOnly(ICollection<TPeer> peers)
    {
        var gone = new List<TPeer>();
        foreach (TPeer peer in _due.Keys)
        {
            if (!peers.Contains(peer))
            {
                gone.Add(peer);
            }
        }

        foreach (TPeer peer in gone)
        {
            _due.Remove(peer);
        }

        RuleLog.Verbose($"SendSchedule.KeepOnly: {gone.Count} gone, {_due.Count} left");
        return _due.Count;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"SendSchedule.Clear: forgets {_due.Count} player(s)");
        _due.Clear();
    }
}
