// ShortList.cs - The next few thousand records of a player who waits for a whole city (NET-27).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     The next few thousand records of a player who waits for a whole city (NET-27). A packet holds at most a few
///     hundred, so it is a waste to look at a hundred thousand for each. The best of every kind are kept for some
///     turns, then all are looked at again. What changes meanwhile is added at once.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class ShortList<T>
{
    /// <summary>With fewer waiting records everything is looked at in every turn.</summary>
    internal const int Many = 3000;

    /// <summary>The most of one kind.</summary>
    internal const int PerKind = 2048;

    /// <summary>Turns until everything is looked at again: before full packets could have used up a kind.</summary>
    internal const int Turns = PerKind / SendOrder<T>.Sorted;

    private readonly Dictionary<SendClass, NearestFew<T>> _best = new();
    private readonly HashSet<T> _known;
    private readonly List<T> _records = new();
    private readonly Queue<T> _sorted = new();
    private int _left;

    internal ShortList(IEqualityComparer<T> same)
    {
        _known = new HashSet<T>(same);
        RuleLog.Verbose($"ShortList: made, {PerKind} of each kind for {Turns} turns");
    }

    /// <summary>Is it good for this turn too?</summary>
    internal bool Serves => _left > 0;

    /// <summary>Everything was looked at. Expected outcome: the best of every kind are kept.</summary>
    internal void Renew(IEnumerable<T> all, IRecordView<T> view)
    {
        End();
        foreach (T record in all)
        {
            (SendClass kind, float value) = view.Rank(record);
            if (!_best.TryGetValue(kind, out NearestFew<T> best))
            {
                best = new NearestFew<T>(PerKind);
                _best[kind] = best;
            }

            best.Add(record, value, out _);
        }

        foreach (NearestFew<T> best in _best.Values)
        {
            best.MoveTo(_sorted);
        }

        foreach (T record in _sorted.Where(_known.Add))
        {
            _records.Add(record);
        }

        _sorted.Clear();
        _left = Turns;
        if (RuleLog.Due("ShortList.Renew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.Renew", RuleLog.DetailSeconds, $"ShortList.Renew: {_records.Count} kept, " +
                                                                    $"{_best.Count} kind(s)");
        }
    }

    /// <summary>A record changed or appeared.</summary>
    internal void Add(T record)
    {
        bool added = Serves && _known.Add(record);
        if (added)
        {
            _records.Add(record);
        }

        if (RuleLog.Due("ShortList.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.Add", RuleLog.DetailSeconds, $"ShortList.Add: added={added}, {_records.Count} " +
                                                                  $"now");
        }
    }

    /// <summary>One turn: its records are looked at by the caller, who leaves out what the player has by now.</summary>
    internal IReadOnlyList<T> Take()
    {
        _left--;
        if (RuleLog.Due("ShortList.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.Take", RuleLog.DetailSeconds, $"ShortList.Take: returns {_records.Count}, good " +
                                                                   $"for {_left} more turn(s)");
        }

        return _records;
    }

    /// <summary>The next turn looks at everything.</summary>
    internal void End()
    {
        if (RuleLog.Due("ShortList.End", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.End", RuleLog.DetailSeconds, $"ShortList.End: had {_records.Count}");
        }

        _left = 0;
        _records.Clear();
        _known.Clear();
    }
}
