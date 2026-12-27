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
    // so many empty lists are kept for the next cells
    private const int MostSpare = 512;

    // the highest rank first, then the nearest; the place only decides between equal ones
    private static readonly Comparison<(int Rank, int Ring, (int, (int, int)) Key)> First = (one, other) =>
    {
        int order = other.Rank.CompareTo(one.Rank);
        order = order == 0 ? one.Ring.CompareTo(other.Ring) : order;
        return order == 0 ? one.Key.CompareTo(other.Key) : order;
    };

    private readonly Dictionary<(int Kind, (int East, int North) Cell), List<T>> _lists = new();
    private readonly List<(int Rank, int Ring, (int, (int, int)) Key)> _order = new();
    private readonly Stack<List<T>> _spare = new();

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
            _lists[(kind, cell)] = list = _spare.Count > 0 ? _spare.Pop() : new List<T>();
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
        _order.Clear();
        foreach ((int Kind, (int East, int North) Cell) key in _lists.Keys)
        {
            _order.Add((order.Rank(key.Kind, key.Cell), order.Ring(key.Cell), key));
        }

        _order.Sort(First);
        for (int i = 0; i < _order.Count && taken < most; i++)
        {
            List<T> list = _lists[_order[i].Key];
            int part = Math.Min(list.Count, most - taken);
            if (part < list.Count)
            {
                FirstOnes.Sort(list, part, compare);
            }

            for (int j = 0; j < part; j++)
            {
                into.Add(list[j]);
            }

            list.RemoveRange(0, part);
            if (list.Count == 0)
            {
                _lists.Remove(_order[i].Key);
                Keep(list);
            }

            TakenFrom = Math.Min(TakenFrom, _order[i].Ring);
            taken += part;
            Count -= part;
        }

        return RuleLog.Decision("WaitBook.Take", taken);
    }

    /// <summary>Looks at everything that waits, in no order.</summary>
    internal void Each(Action<T> look)
    {
        foreach (List<T> list in _lists.Values)
        {
            list.ForEach(look);
        }

        RuleLog.Verbose($"WaitBook.Each: {Count} wait");
    }

    /// <summary>Takes out all that are wanted, wherever they are. Expected outcome: so many.</summary>
    internal int Lift(Predicate<T> wanted, List<T> into)
    {
        int before = into.Count;
        foreach (List<T> list in _lists.Values)
        {
            into.AddRange(list.FindAll(wanted));
            list.RemoveAll(wanted);
        }

        // an empty cell would still count as one in which something waits
        foreach ((int, (int, int)) key in _lists.Keys.Where(key => _lists[key].Count == 0).ToList())
        {
            Keep(_lists[key]);
            _lists.Remove(key);
        }

        int lifted = into.Count - before;
        Count -= lifted;
        return RuleLog.Decision("WaitBook.Lift", lifted);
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

    private void Keep(List<T> list)
    {
        if (_spare.Count < MostSpare)
        {
            _spare.Push(list);
        }

        if (RuleLog.Due("WaitBook.Keep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaitBook.Keep", RuleLog.DetailSeconds, $"WaitBook.Keep: {_spare.Count} spare");
        }
    }
}
