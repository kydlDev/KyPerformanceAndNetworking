// NearestFew.cs - Keeps the few best of many, so not everything has to be sorted (NET-05).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Keeps the few best of many (NET-05). The lowest value is the best; of two equal ones the one that was added
///     first.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class NearestFew<T>
{
    // a heap in a list: below every place are two others
    private const int Below = 2;

    // the worst of the kept ones is always at place 0
    private readonly List<Entry> _heap = new();
    private readonly int _most;
    private int _added;

    internal NearestFew(int most)
    {
        _most = most;
        RuleLog.Verbose($"NearestFew: keeps {most}");
    }

    internal int Count => _heap.Count;

    /// <summary>Expected outcome: false when nothing had to go; else true and the one that is not kept.</summary>
    internal bool Add(T item, float value, out T dropped)
    {
        var entry = new Entry(item, value, _added);
        _added++;
        bool full = _heap.Count >= _most;
        dropped = item;
        if (!full)
        {
            _heap.Add(entry);
            Up(_heap.Count - 1);
        }
        else if (entry.IsBetterThan(_heap[0]))
        {
            dropped = _heap[0].Item;
            _heap[0] = entry;
            Down();
        }
        else
        {
            // worse than all that are kept
        }

        if (RuleLog.Due("NearestFew.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFew.Add", RuleLog.DetailSeconds, $"NearestFew.Add: value={value:0.0}, kept={Count}");
        }

        return full;
    }

    /// <summary>Hands out all kept ones, the best first, and starts again empty.</summary>
    internal void MoveTo(Queue<T> result)
    {
        _heap.Sort((a, b) => a.IsBetterThan(b) ? -1 : 1);
        foreach (Entry entry in _heap)
        {
            result.Enqueue(entry.Item);
        }

        if (RuleLog.Due("NearestFew.MoveTo", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFew.MoveTo", RuleLog.DetailSeconds, $"NearestFew.MoveTo: {Count} of {_added}");
        }

        _heap.Clear();
        _added = 0;
    }

    private void Up(int place)
    {
        int at = place;
        while (at > 0 && _heap[(at - 1) / Below].IsBetterThan(_heap[at]))
        {
            Swap(at, (at - 1) / Below);
            at = (at - 1) / Below;
        }

        if (RuleLog.Due("NearestFew.Up", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFew.Up", RuleLog.DetailSeconds, $"NearestFew.Up: {place} -> {at}");
        }
    }

    private void Down()
    {
        int at = 0;
        int worst = Worst(at);
        while (worst != at)
        {
            Swap(at, worst);
            at = worst;
            worst = Worst(at);
        }

        if (RuleLog.Due("NearestFew.Down", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFew.Down", RuleLog.DetailSeconds, $"NearestFew.Down: 0 -> {at}");
        }
    }

    // the worst of a place and the two places below it
    private int Worst(int at)
    {
        int worst = at;
        for (int below = Below * at + 1; below <= Below * at + Below && below < _heap.Count; below++)
        {
            worst = _heap[worst].IsBetterThan(_heap[below]) ? below : worst;
        }

        if (RuleLog.Due("NearestFew.Worst", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestFew.Worst", RuleLog.DetailSeconds, $"NearestFew.Worst: {at} -> {worst}");
        }

        return worst;
    }

    private void Swap(int a, int b)
    {
        (_heap[a], _heap[b]) = (_heap[b], _heap[a]);
    }

    private readonly record struct Entry
    {
        private readonly int _place;
        private readonly float _value;

        internal Entry(T item, float value, int place)
        {
            Item = item;
            // a broken object has no place: no number compares with that, and it would keep better ones out
            _value = float.IsNaN(value) ? float.PositiveInfinity : value;
            _place = place;
            if (RuleLog.Due("NearestFew.Entry", RuleLog.DetailSeconds))
            {
                RuleLog.Every("NearestFew.Entry", RuleLog.DetailSeconds, $"NearestFew.Entry: {value:0.0} at {place}");
            }
        }

        internal T Item { get; }

        internal bool IsBetterThan(Entry other)
        {
            return _value < other._value || (Exactly.Same(_value, other._value) && _place < other._place);
        }
    }
}
