// NearestFirst.cs - Hands out candidates from the nearest to the farthest, as few as are asked for (SIM-09).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Creatures.Domain;

/// <summary>
///     Hands out candidates from the nearest to the farthest (SIM-09). Nothing is sorted: most searches end after a
///     few. Of two candidates at the same distance the one that was added first comes first, as in the game.
/// </summary>
/// <typeparam name="T">What is searched for.</typeparam>
internal sealed class NearestFirst<T>
    where T : class
{
    private float[] _distances = new float[64];
    private T[] _items = new T[64];

    internal int Count { get; private set; }

    internal void Add(T item, float distance)
    {
        if (Count == _items.Length)
        {
            Array.Resize(ref _items, Count * Units.Twice);
            Array.Resize(ref _distances, Count * Units.Twice);
        }

        _items[Count] = item;
        _distances[Count] = distance;
        Count++;
        if (RuleLog.Due("NearestFirst.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFirst.Add", RuleLog.DetailSeconds,
                $"NearestFirst.Add: distance={distance:0.0}m, candidates={Count}");
        }
    }

    /// <summary>Expected outcome: the nearest one that was not handed out yet, or null.</summary>
    internal T Take()
    {
        int nearest = -1;
        for (int i = 0; i < Count; i++)
        {
            if (_items[i] != null && (nearest < 0 || _distances[i] < _distances[nearest]))
            {
                nearest = i;
            }
        }

        T taken = nearest < 0 ? null : _items[nearest];
        if (nearest >= 0)
        {
            _items[nearest] = null;
        }

        if (RuleLog.Due("NearestFirst.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFirst.Take", RuleLog.DetailSeconds, $"NearestFirst.Take: place {nearest} of {Count}");
        }

        return taken;
    }

    internal void Clear()
    {
        Array.Clear(_items, 0, Count);
        Count = 0;
        if (RuleLog.Due("NearestFirst.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFirst.Clear", RuleLog.DetailSeconds, $"NearestFirst.Clear: room for {_items.Length}");
        }
    }
}
