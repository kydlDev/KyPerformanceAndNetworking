// SendOrder.cs - In which order the waiting records of one player are sent (NET-05).

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     In which order the waiting records of one player are sent (NET-05). Every kind of thing with waiting records
///     gets its share of each packet, so a fight comes first and scenery still gets through. A share that is not needed
///     goes to the others. Within a kind the game's own value decides: distance, less for what waited longer.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class SendOrder<T>
{
    /// <summary>More records than one packet can hold; the rest need not be in order.</summary>
    internal const int Sorted = 256;

    // shares of a packet for Urgent, Fight, Actor, Interactive, World, Scenery, Late
    private static readonly int[] InPlay = { 10, 8, 6, 3, 2, 1, 5 };

    // somebody who is still loading needs the ground and the pieces he will stand on
    private static readonly int[] WhileLoading = { 3, 1, 1, 3, 12, 3, 3 };
    private readonly NearestFew<T>[] _best;
    private readonly int[] _credit = new int[InPlay.Length];
    private readonly Queue<T>[] _queues;
    private readonly List<T> _rest = new();

    internal SendOrder()
    {
        _best = InPlay.Select(_ => new NearestFew<T>(Sorted)).ToArray();
        _queues = InPlay.Select(_ => new Queue<T>()).ToArray();
        RuleLog.Verbose($"SendOrder: {InPlay.Length} kinds, sorts {Sorted}");
    }

    internal void Add(T item, SendClass kind, float value)
    {
        if (_best[(int)kind].Add(item, value, out T dropped))
        {
            _rest.Add(dropped);
        }

        if (RuleLog.Due("SendOrder.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendOrder.Add", RuleLog.DetailSeconds, $"SendOrder.Add: {kind}, value={value:0.0}");
        }
    }

    /// <summary>
    ///     Writes everything that was added into the list, in the order to send. Expected outcome: nothing is lost and
    ///     nothing is there twice.
    /// </summary>
    internal void MoveTo(List<T> result, bool loading)
    {
        for (int i = 0; i < _best.Length; i++)
        {
            _best[i].MoveTo(_queues[i]);
            _credit[i] = 0;
        }

        result.Clear();
        int[] shares = loading ? WhileLoading : InPlay;
        int next = Next(shares);
        while (next >= 0 && result.Count < Sorted)
        {
            result.Add(_queues[next].Dequeue());
            next = Next(shares);
        }

        // the last question took a turn for a kind that is not used any more: the queues are emptied below
        foreach (Queue<T> queue in _queues)
        {
            result.AddRange(queue);
            queue.Clear();
        }

        result.AddRange(_rest);
        _rest.Clear();
        if (RuleLog.Due("SendOrder.MoveTo", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendOrder.MoveTo", RuleLog.DetailSeconds,
                $"SendOrder.MoveTo: {result.Count} record(s), loading={loading}");
        }
    }

    // every waiting kind gains its share, the one with the most takes the place and pays for it: an even mix
    private int Next(int[] shares)
    {
        int best = -1;
        int all = 0;
        for (int i = 0; i < shares.Length; i++)
        {
            if (_queues[i].Count > 0)
            {
                _credit[i] += shares[i];
                all += shares[i];
                best = best < 0 || _credit[i] > _credit[best] ? i : best;
            }
        }

        if (best >= 0)
        {
            _credit[best] -= all;
        }

        if (RuleLog.Due("SendOrder.Next", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendOrder.Next", RuleLog.DetailSeconds, $"SendOrder.Next: kind {best}, shares={all}");
        }

        return best;
    }
}
