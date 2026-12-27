// WaitBook.cs - What is still to be created, by kind and place, so nobody goes through all of it (STR-01).

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     What is still to be created, by kind and place (STR-01). The game sorts everything that waits in every run; in a
///     large city that are tens of thousands of objects, for the fifty that are created then. Here only the cells of 16
///     m are sorted, a few hundred, each time some are taken: so the order follows the player (STR-30).
/// </summary>
internal sealed class WaitBook<T>
{
    private readonly Dictionary<(int Kind, (int East, int North) Cell), List<T>> _lists = new();

    /// <summary>How many wait.</summary>
    internal int Count { get; private set; }

    /// <summary>How near was the nearest one that was taken last? In rings around the player.</summary>
    internal int TakenFrom { get; private set; } = int.MaxValue;

    /// <param name="kind">The game's kind of the object.</param>
    /// <param name="cell">Where it is, see <see cref="ViewOrder.CellOf" />.</param>
    /// <param name="item">What waits.</param>
    internal void Put(int kind, (int East, int North) cell, T item)
    {
        if (!_lists.TryGetValue((kind, cell), out List<T> list))
        {
            _lists[(kind, cell)] = list = new List<T>();
        }

        list.Add(item);
        Count++;
        if (RuleLog.Due("WaitBook.Put", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaitBook.Put", RuleLog.DetailSeconds, $"WaitBook.Put: kind {kind}, cell {cell}, {Count} " +
                                                                 $"wait");
        }
    }

    /// <summary>Takes the first ones out. Expected outcome: so many, or all when there are fewer.</summary>
    internal int Take(int most, ViewOrder order, Comparison<T> compare, List<T> into)
    {
        int taken = 0;
        TakenFrom = int.MaxValue;
        var keys = _lists.Keys.OrderByDescending(key => order.Rank(key.Kind, key.Cell))
            .ThenBy(key => order.Ring(key.Cell)).ToList();
        for (int i = 0; i < keys.Count && taken < most; i++)
        {
            List<T> list = _lists[keys[i]];
            int part = Math.Min(list.Count, most - taken);
            if (part < list.Count)
            {
                FirstOnes.Sort(list, part, compare);
            }

            into.AddRange(list.GetRange(0, part));
            list.RemoveRange(0, part);
            if (list.Count == 0)
            {
                _lists.Remove(keys[i]);
            }

            TakenFrom = Math.Min(TakenFrom, order.Ring(keys[i].Cell));
            taken += part;
            Count -= part;
        }

        return RuleLog.Decision("WaitBook.Take", taken);
    }

    /// <summary>The nearest ring in which something waits; a very large number when nothing does.</summary>
    internal int FirstRing(ViewOrder order)
    {
        int ring = int.MaxValue;
        foreach ((int Kind, (int East, int North) Cell) key in _lists.Keys)
        {
            ring = Math.Min(ring, order.Ring(key.Cell));
        }

        return RuleLog.Decision("WaitBook.FirstRing", ring);
    }

    internal void Clear()
    {
        if (RuleLog.Due("WaitBook.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaitBook.Clear", RuleLog.DetailSeconds, $"WaitBook.Clear: {Count} waited");
        }

        _lists.Clear();
        Count = 0;
        TakenFrom = int.MaxValue;
    }
}
