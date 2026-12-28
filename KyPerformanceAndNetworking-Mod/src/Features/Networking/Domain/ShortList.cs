// ShortList.cs - The next few thousand records of a player who waits for a whole city (NET-28).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     The next few thousand records of a player who waits for a whole city (NET-28). A packet holds at most a few
///     hundred, so it is a waste to look at a hundred thousand for each. The best of every kind are kept in their
///     order, and each packet gets only the first few hundred that he does not have yet: looking at all kept ones took
///     9 ms for a packet of 8 KB, so a base of 100,000 pieces took a minute (2026-12-27). What changes meanwhile is
///     there at once.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class ShortList<T>
{
    /// <summary>With fewer waiting records everything is looked at in every turn.</summary>
    internal const int Many = 3000;

    /// <summary>The most of one kind that are kept.</summary>
    internal const int PerKind = 2048;

    /// <summary>So many of one kind for a packet; more never fit.</summary>
    internal const int PerPacket = SendOrder<T>.Sorted;

    /// <summary>Packets until everything is looked at again: by then the player may have gone on a little.</summary>
    internal const int Packets = 100;

    private readonly HashSet<T> _changed;
    private readonly List<Pile> _piles = new();
    private int _left;

    internal ShortList(IEqualityComparer<T> same)
    {
        _changed = new HashSet<T>(same);
        RuleLog.Verbose($"ShortList: made, {PerKind} of each kind for {Packets} packets");
    }

    /// <summary>Is it good for this packet too? Not when a kind is nearly used up while more of it waits.</summary>
    internal bool Serves => _left > 0 && _changed.Count < Many && !_piles.Exists(pile => pile.IsLow);

    /// <summary>Everything was looked at. Expected outcome: the best of every kind are kept.</summary>
    /// <param name="all">What was looked at.</param>
    /// <param name="view">Tells the kind and the order.</param>
    /// <param name="farther">Are farther walls and floors waiting that were not looked at?</param>
    internal void Renew(IEnumerable<T> all, IRecordView<T> view, bool farther)
    {
        End();
        var best = new Dictionary<SendClass, NearestFew<T>>();
        foreach (T record in all)
        {
            (SendClass kind, float value) = view.Rank(record);
            if (!best.TryGetValue(kind, out NearestFew<T> few))
            {
                best[kind] = few = new NearestFew<T>(PerKind);
            }

            few.Add(record, value, out _);
        }

        foreach (KeyValuePair<SendClass, NearestFew<T>> kind in best)
        {
            bool more = kind.Value.Count >= PerKind || (farther && kind.Key == SendClass.World);
            var sorted = new Queue<T>();
            kind.Value.MoveTo(sorted);
            _piles.Add(new Pile { Records = sorted.ToArray(), HasMore = more });
        }

        _left = Packets;
        if (RuleLog.Due("ShortList.Renew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.Renew", RuleLog.DetailSeconds, $"ShortList.Renew: " +
                                                                    $"{_piles.Sum(pile => pile.Records.Length)} " +
                                                                    $"kept, {_piles.Count} kind(s)");
        }
    }

    /// <summary>A record changed or appeared.</summary>
    internal void Add(T record)
    {
        bool added = _left > 0 && _changed.Add(record);
        if (RuleLog.Due("ShortList.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.Add", RuleLog.DetailSeconds, $"ShortList.Add: added={added}, {_changed.Count} " +
                                                                  $"now");
        }
    }

    /// <summary>One packet: the first ones of each kind, and all that changed.</summary>
    /// <param name="owed">Does the player still have to get it?</param>
    /// <param name="into">Where they go.</param>
    internal void Take(Func<T, bool> owed, List<T> into)
    {
        _left--;
        _changed.RemoveWhere(record => !owed(record));
        into.AddRange(_changed);
        foreach (Pile pile in _piles)
        {
            // what went out lies in front, so the next packet begins behind it
            while (pile.From < pile.Records.Length && !owed(pile.Records[pile.From]))
            {
                pile.From++;
            }

            int taken = 0;
            for (int i = pile.From; i < pile.Records.Length && taken < PerPacket; i++)
            {
                T record = pile.Records[i];
                if (!_changed.Contains(record) && owed(record))
                {
                    into.Add(record);
                    taken++;
                }
            }
        }

        if (RuleLog.Due("ShortList.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.Take", RuleLog.DetailSeconds, $"ShortList.Take: {into.Count} so far, " +
                                                                   $"{_changed.Count} changed, good for {_left} more " +
                                                                   $"packet(s)");
        }
    }

    /// <summary>The next packet looks at everything.</summary>
    internal void End()
    {
        if (RuleLog.Due("ShortList.End", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShortList.End", RuleLog.DetailSeconds, $"ShortList.End: had {_piles.Count} kind(s)");
        }

        _left = 0;
        _piles.Clear();
        _changed.Clear();
    }

    private sealed class Pile
    {
        internal T[] Records { get; set; }

        /// <summary>Was it full, so that more of the kind waits outside?</summary>
        internal bool HasMore { get; set; }

        internal int From { get; set; }

        // the last packet lies behind the place where it began, so two packets must be left
        internal bool IsLow => HasMore && Records.Length - From < Units.Twice * PerPacket;
    }
}
