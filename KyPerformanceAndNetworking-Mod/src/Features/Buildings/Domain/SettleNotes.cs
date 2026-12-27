// SettleNotes.cs - Values that still change wait until they stand still (NET-42).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     Values that still change wait until they stand still (NET-42). Each new value of the same thing begins the wait
///     again, and only the last one counts.
/// </summary>
/// <typeparam name="T">The thing.</typeparam>
internal sealed class SettleNotes<T>
{
    /// <summary>So long a value must stay the same, in seconds.</summary>
    internal const double Quiet = 20d;

    private readonly Dictionary<T, (float Value, double At)> _notes = new();
    private readonly Queue<T> _order = new();

    internal int Count => _notes.Count;

    /// <summary>Notes a value instead of storing it.</summary>
    internal void Note(T thing, float value, double now)
    {
        bool isNew = !_notes.ContainsKey(thing);
        _notes[thing] = (value, now);
        if (isNew)
        {
            _order.Enqueue(thing);
        }

        if (RuleLog.Due("SettleNotes.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettleNotes.Note", RuleLog.DetailSeconds, $"SettleNotes.Note: {value:0.0}, new={isNew}, " +
                                                                     $"{Count} wait");
        }
    }

    /// <summary>Hands out what has settled. Expected outcome: so many of the oldest notes were looked at.</summary>
    /// <param name="most">Looks at no more than these.</param>
    /// <param name="now">Seconds.</param>
    /// <param name="store">Gets every value that has settled.</param>
    internal int Round(int most, double now, Action<T, float> store)
    {
        int looks = Math.Min(most, _order.Count);
        for (int i = 0; i < looks; i++)
        {
            T thing = _order.Dequeue();
            (float value, double at) = _notes[thing];
            if (now - at >= Quiet)
            {
                _notes.Remove(thing);
                store(thing, value);
            }
            else
            {
                _order.Enqueue(thing);
            }
        }

        return RuleLog.Decision("SettleNotes.Round", looks);
    }

    /// <summary>Hands out everything, settled or not.</summary>
    internal void Finish(Action<T, float> store)
    {
        RuleLog.Verbose($"SettleNotes.Finish: {Count} waited");
        foreach (KeyValuePair<T, (float Value, double At)> one in _notes)
        {
            store(one.Key, one.Value.Value);
        }

        _notes.Clear();
        _order.Clear();
    }
}
