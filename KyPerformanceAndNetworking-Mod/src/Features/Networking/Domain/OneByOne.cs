// OneByOne.cs - Takes the players of one round after the other, a few per frame (OWN-02).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>Takes the players of one round after the other, a few per frame (OWN-02).</summary>
/// <typeparam name="T">The game's object for one player.</typeparam>
internal sealed class OneByOne<T>
{
    /// <summary>Seconds after which everybody had a turn, also with many players and few frames.</summary>
    internal const double RoundSeconds = 1d;

    private readonly Queue<T> _waiting = new();
    private int _all;

    internal int Waiting => _waiting.Count;

    /// <summary>A new round starts. Expected outcome: everybody waits, in the given order.</summary>
    internal void Begin(IEnumerable<T> all)
    {
        _waiting.Clear();
        foreach (T one in all)
        {
            _waiting.Enqueue(one);
        }

        _all = _waiting.Count;
        if (RuleLog.Due("OneByOne.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OneByOne.Begin", RuleLog.DetailSeconds, $"OneByOne.Begin: {_all} waiting");
        }
    }

    /// <summary>
    ///     Somebody needs a turn now. Expected outcome: he is served in the next frame when nobody else waits.
    /// </summary>
    internal void Add(T one)
    {
        _waiting.Enqueue(one);
        _all = Math.Max(_all, _waiting.Count);
        if (RuleLog.Due("OneByOne.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OneByOne.Add", RuleLog.DetailSeconds, $"OneByOne.Add: {_waiting.Count} waiting");
        }
    }

    /// <summary>How many get their turn in this frame. Expected outcome: 0 only when nobody waits.</summary>
    internal int Share(double frameSeconds)
    {
        int share = Math.Min(_waiting.Count, Math.Max(1, (int)Math.Ceiling(_all * frameSeconds / RoundSeconds)));
        if (RuleLog.Due("OneByOne.Share", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OneByOne.Share", RuleLog.DetailSeconds,
                $"OneByOne.Share: {_waiting.Count} of {_all} waiting -> {share}");
        }

        return share;
    }

    internal T Take()
    {
        return RuleLog.Decision("OneByOne.Take", _waiting.Dequeue());
    }

    internal void Clear()
    {
        RuleLog.Verbose($"OneByOne.Clear: {_waiting.Count} were waiting");
        _waiting.Clear();
        _all = 0;
    }
}
