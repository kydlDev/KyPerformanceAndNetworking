// CalmMoves.cs - A creature only changes hands for a clear and lasting gain (OWN-03).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>
///     A creature only changes hands for a clear and lasting gain (OWN-03). Somebody must be better at several looks in
///     a row; after a move there is a pause that doubles with every further move; going back needs twice the gain.
/// </summary>
internal sealed class CalmMoves<TCreature>
{
    /// <summary>The least gain, in milliseconds.</summary>
    internal const double Margin = 50d;

    /// <summary>So many looks in a row must agree.</summary>
    internal const int Looks = 3;

    /// <summary>The first pause after a move, in seconds.</summary>
    internal const double Hold = 20d;

    /// <summary>The longest pause.</summary>
    internal const double LongestHold = 120d;

    /// <summary>Moves within so many seconds belong together.</summary>
    internal const double Together = 300d;

    private readonly Dictionary<TCreature, State> _states = new();

    /// <summary>Expected outcome: true when the creature should go to the other player now.</summary>
    internal bool Moves(TCreature creature, long to, double gain, double now)
    {
        if (!_states.TryGetValue(creature, out State state))
        {
            _states[creature] = state = new State();
        }

        bool clear = gain >= Margin * (to == state.Before ? 2d : 1d);
        state.Agree = NextCount(state, to, clear);
        state.For = to;
        state.SeenAt = now;
        bool moves = state.Agree >= Looks && now - state.MovedAt >= state.Pause;
        if (RuleLog.Due("CalmMoves.Moves", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CalmMoves.Moves", RuleLog.DetailSeconds, $"CalmMoves.Moves: gain {gain:0}ms, " +
                                                                    $"{state.Agree} look(s), returns {moves}");
        }

        return moves;
    }

    /// <summary>It was moved.</summary>
    internal void Moved(TCreature creature, long from, double now)
    {
        if (!_states.TryGetValue(creature, out State state))
        {
            _states[creature] = state = new State { SeenAt = now };
        }

        state.Pause = now - state.MovedAt < Together ? Math.Min(LongestHold, state.Pause * Units.Twice) : Hold;
        state.MovedAt = now;
        state.Before = from;
        state.Agree = 0;
        RuleLog.Verbose($"CalmMoves.Moved: from {from}, stays for {state.Pause:0}s");
    }

    /// <summary>Forgets creatures that nobody looked at for a while.</summary>
    internal void Tidy(double now)
    {
        var old = _states.Where(one => now - one.Value.SeenAt > Together).Select(one => one.Key).ToList();
        old.ForEach(creature => _states.Remove(creature));
        RuleLog.Verbose($"CalmMoves.Tidy: {old.Count} forgotten, {_states.Count} left");
    }

    internal void Clear()
    {
        if (RuleLog.Due("CalmMoves.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CalmMoves.Clear", RuleLog.DetailSeconds, $"CalmMoves.Clear: {_states.Count} creature(s)");
        }

        _states.Clear();
    }

    private static int NextCount(State state, long to, bool clear)
    {
        int count = clear ? 1 : 0;
        if (clear && state.For == to)
        {
            count = state.Agree + 1;
        }

        if (RuleLog.Due("CalmMoves.NextCount", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CalmMoves.NextCount", RuleLog.DetailSeconds, $"CalmMoves.NextCount: clear={clear}, " +
                                                                        $"returns {count}");
        }

        return count;
    }

    private sealed class State
    {
        internal int Agree { get; set; }

        internal long Before { get; set; }

        internal long For { get; set; }

        internal double MovedAt { get; set; } = double.NegativeInfinity;

        internal double Pause { get; set; } = Hold;

        internal double SeenAt { get; set; }
    }
}
