// SendSchedule.cs - Whose turn it is to be sent data: every player has a due time of his own (NET-01).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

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

    /// <summary>The least time between two turns of one player, also when something is urgent, in seconds.</summary>
    internal const double LeastGap = 0.025d;

    private const double Half = 0.5d;
    private readonly Dictionary<TPeer, (double Due, double Last, int Idle)> _turns = new();

    internal int Count => _turns.Count;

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
            double due = _turns.TryGetValue(peers[i], out (double Due, double Last, int Idle) turn)
                ? turn.Due
                : double.MinValue;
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

    /// <summary>How many turns in a row had nothing for this player, the one that ends now included.</summary>
    internal int IdleTurns(TPeer peer, bool sent)
    {
        int result = sent || !_turns.TryGetValue(peer, out (double Due, double Last, int Idle) turn)
            ? 0
            : turn.Idle + 1;
        return RuleLog.Decision("SendSchedule.IdleTurns", result);
    }

    /// <summary>The player had his turn. Expected outcome: the time of his next one.</summary>
    internal double Served(TPeer peer, double now, double interval, bool sent)
    {
        int idle = IdleTurns(peer, sent);
        double before = _turns.TryGetValue(peer, out (double Due, double Last, int Idle) turn) ? turn.Due : now;
        double next = Math.Max(before + interval, now + interval * Half);
        _turns[peer] = (next, now, idle);
        if (RuleLog.Due("SendSchedule.Served", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendSchedule.Served", RuleLog.DetailSeconds,
                $"SendSchedule.Served: interval={interval * Units.MsPerSecond:0}ms, idle turns={idle}, next in " +
                $"{(next - now) * Units.MsPerSecond:0}ms");
        }

        return next;
    }

    /// <summary>
    ///     Something urgent waits for this player: his turn comes now, but never sooner than the least gap after the
    ///     last one. Expected outcome: when his turn is.
    /// </summary>
    internal double Hurry(TPeer peer, double now)
    {
        double due = now;
        if (_turns.TryGetValue(peer, out (double Due, double Last, int Idle) turn))
        {
            due = Math.Min(turn.Due, Math.Max(now, turn.Last + LeastGap));
            _turns[peer] = (due, turn.Last, 0);
        }

        if (RuleLog.Due("SendSchedule.Hurry", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendSchedule.Hurry", RuleLog.DetailSeconds,
                $"SendSchedule.Hurry: next in {(due - now) * Units.MsPerSecond:0}ms");
        }

        return due;
    }

    /// <summary>Forgets players who left. Expected outcome: how many are still known.</summary>
    internal int KeepOnly(ICollection<TPeer> peers)
    {
        var gone = _turns.Keys.Where(peer => !peers.Contains(peer)).ToList();
        foreach (TPeer peer in gone)
        {
            _turns.Remove(peer);
        }

        RuleLog.Verbose($"SendSchedule.KeepOnly: {gone.Count} gone, {_turns.Count} left");
        return _turns.Count;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"SendSchedule.Clear: forgets {_turns.Count} player(s)");
        _turns.Clear();
    }
}
