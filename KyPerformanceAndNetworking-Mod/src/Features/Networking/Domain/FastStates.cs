// FastStates.cs - The newest known state of everything that moves, from the fast lane (NET-12).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     The newest known state of everything that moves, from the fast lane (NET-12). Fast messages can come late, twice
///     or never. The game numbers every change of a record and every change of its owner; these two numbers tell which
///     state is newer, without any clock.
/// </summary>
internal sealed class FastStates<TId, TState>
{
    /// <summary>After this time the normal record has long arrived.</summary>
    internal const double KeptSeconds = 1.5d;

    private readonly Dictionary<TId, Entry> _known = new();
    private long _order;

    internal IEnumerable<KeyValuePair<TId, Entry>> All => _known;

    /// <summary>
    ///     Expected outcome: true when it was taken. Not when the record or the lane knows something newer, or when it
    ///     is about another owner than the one known here.
    /// </summary>
    internal bool Take(TId id, (ushort Owner, uint Data) state, (ushort Owner, uint Data) record, TState value,
        double now)
    {
        bool newer = !_known.TryGetValue(id, out Entry last) || last.Owner != state.Owner || state.Data > last.Data;
        newer = newer && state.Owner == record.Owner && state.Data > record.Data;
        if (newer)
        {
            _known[id] = new Entry
            {
                Owner = state.Owner,
                Data = state.Data,
                Value = value,
                At = now,
                Order = ++_order
            };
        }

        return RuleLog.Decision("FastStates.Take", newer);
    }

    /// <summary>Is this state still ahead of the normal record? If so, the record must not pull it back.</summary>
    internal static bool IsAhead(Entry entry, ushort owner, uint data)
    {
        return RuleLog.Decision("FastStates.IsAhead", entry.Owner == owner && entry.Data > data);
    }

    internal void Clean(double now)
    {
        var old = _known.Where(one => now - one.Value.At > KeptSeconds).Select(one => one.Key).ToList();
        old.ForEach(id => _known.Remove(id));
        if (RuleLog.Due("FastStates.Clean", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastStates.Clean", RuleLog.DetailSeconds, $"FastStates.Clean: {old.Count} old, " +
                                                                     $"{_known.Count} left");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"FastStates.Clear: {_known.Count} state(s)");
        _known.Clear();
    }

    internal record struct Entry
    {
        internal double At;
        internal uint Data;
        internal long Order;
        internal ushort Owner;
        internal TState Value;
    }
}
