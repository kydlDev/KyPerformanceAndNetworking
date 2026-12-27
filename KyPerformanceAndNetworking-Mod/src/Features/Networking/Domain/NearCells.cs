// NearCells.cs - What waits for a player, by place, so only what is near is looked at (NET-28).

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     What waits for a player, by place, so only what is near is looked at (NET-28). To find the next two thousand of
///     140,000 waiting records all of them were looked at: 80 to 110 ms in one frame of the server, several times a
///     second (measured on 2026-12-27). Here only the cells are sorted, and the nearest ones opened.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class NearCells<T>
{
    private readonly Dictionary<(int East, int North), HashSet<T>> _cells = new();
    private readonly HashSet<T> _first;
    private readonly IEqualityComparer<T> _same;

    internal NearCells(IEqualityComparer<T> same)
    {
        _same = same;
        _first = new HashSet<T>(same);
        RuleLog.Verbose($"NearCells: made, {_cells.Count} cell(s)");
    }

    /// <summary>About so many wait; some that went out meanwhile are still counted.</summary>
    internal int Count { get; private set; }

    /// <param name="record">What waits.</param>
    /// <param name="cell">Where it is.</param>
    /// <param name="first">It must not wait for its turn by distance: ground, creatures, a new owner.</param>
    internal void Add(T record, (int East, int North) cell, bool first)
    {
        HashSet<T> place = _first;
        if (!first && !_cells.TryGetValue(cell, out place))
        {
            _cells[cell] = place = new HashSet<T>(_same);
        }

        Count += place.Add(record) ? 1 : 0;
        if (RuleLog.Due("NearCells.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearCells.Add", RuleLog.DetailSeconds, $"NearCells.Add: cell {cell}, first={first}, " +
                                                                  $"{Count} wait");
        }
    }

    /// <summary>
    ///     The nearest ones that still wait. Expected outcome: true when farther ones were left out; all of the same
    ///     distance come together.
    /// </summary>
    /// <param name="enough">With so many no farther cell is opened.</param>
    /// <param name="ring">How far a cell is from the player.</param>
    /// <param name="owed">Does he still have to get it?</param>
    /// <param name="into">Where they go.</param>
    internal bool Collect(int enough, Func<(int East, int North), int> ring, Func<T, bool> owed, List<T> into)
    {
        Count -= _first.RemoveWhere(record => !owed(record));
        into.AddRange(_first);
        var order = _cells.Keys.Select(cell => (Cell: cell, Ring: ring(cell))).OrderBy(one => one.Ring).ToList();
        int taken = 0;
        int next = 0;
        while (next < order.Count && (taken < enough || order[next].Ring == order[next - 1].Ring))
        {
            HashSet<T> place = _cells[order[next].Cell];
            Count -= place.RemoveWhere(record => !owed(record));
            into.AddRange(place);
            taken += place.Count;
            if (place.Count == 0)
            {
                _cells.Remove(order[next].Cell);
            }

            next++;
        }

        return RuleLog.Decision("NearCells.Collect", next < order.Count);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"NearCells.Clear: {Count} in {_cells.Count} cell(s)");
        _cells.Clear();
        _first.Clear();
        Count = 0;
    }
}
