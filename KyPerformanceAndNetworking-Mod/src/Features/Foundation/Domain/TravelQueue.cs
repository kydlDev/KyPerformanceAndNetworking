// TravelQueue.cs - Checks that can only have another answer after the player went some way (FND-17).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Checks that can only have another answer after the player went some way (FND-17). Each one waits for so many
///     metres; while he stands still nothing is due, however many wait.
/// </summary>
internal sealed class TravelQueue<T>
{
    private readonly SortedDictionary<int, List<T>> _due = new();

    /// <summary>Metres the player has gone since the start.</summary>
    internal double Travelled { get; private set; }

    internal int Count { get; private set; }

    internal void Add(T one, double metres)
    {
        // whole metres, and never later than needed
        int at = (int)Math.Floor(Travelled + Math.Max(0d, metres));
        if (!_due.TryGetValue(at, out List<T> list))
        {
            _due[at] = list = new List<T>();
        }

        list.Add(one);
        Count++;
        RuleLog.Decision("TravelQueue.Add", at);
    }

    /// <summary>He went so far; returns what has to be checked now.</summary>
    internal List<T> Go(double metres)
    {
        Travelled += metres;
        var now = new List<T>();
        var passed = new List<int>();
        foreach (KeyValuePair<int, List<T>> one in _due)
        {
            if (one.Key >= Travelled)
            {
                break;
            }

            now.AddRange(one.Value);
            passed.Add(one.Key);
        }

        passed.ForEach(at => _due.Remove(at));
        Count -= now.Count;
        return RuleLog.Decision("TravelQueue.Go", now);
    }

    internal void Clear()
    {
        RuleLog.Decision("TravelQueue.Clear", Count);
        _due.Clear();
        Count = 0;
    }
}
