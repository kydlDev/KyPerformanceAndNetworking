// OldEntries.cs - Forgets the old entries of a list that only grows, a few at a time (SAV-09).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Memory.Domain;

/// <summary>
///     Forgets the old entries of a list that only grows, a few at a time (SAV-09). An entry is old when it was there,
///     with the same value, at two looks that are far enough apart.
/// </summary>
internal sealed class OldEntries<TKey>
{
    /// <summary>Entries stay at least so many seconds, however long somebody is silent.</summary>
    internal const double KeepSeconds = 1800d;

    /// <summary>So many are forgotten in one go.</summary>
    internal const int AtOnce = 500;

    private readonly Queue<KeyValuePair<TKey, long>> _old = new();
    private double _lookedAt = double.NegativeInfinity;
    private KeyValuePair<TKey, long>[] _seen = { };

    /// <summary>Expected outcome: how many entries were forgotten now.</summary>
    internal int Forget(IDictionary<TKey, long> list, double now)
    {
        if (now - _lookedAt >= KeepSeconds)
        {
            foreach (KeyValuePair<TKey, long> entry in _seen)
            {
                _old.Enqueue(entry);
            }

            _seen = list.ToArray();
            _lookedAt = now;
            RuleLog.Verbose($"OldEntries.Forget: {_seen.Length} in the list, {_old.Count} may be old");
        }

        int forgotten = 0;
        for (int i = 0; i < AtOnce && _old.Count > 0; i++)
        {
            // with another value it was added again in the meantime
            forgotten += ((ICollection<KeyValuePair<TKey, long>>)list).Remove(_old.Dequeue()) ? 1 : 0;
        }

        if (RuleLog.Due("OldEntries.Forget.Done", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OldEntries.Forget.Done", RuleLog.DetailSeconds, $"OldEntries.Forget.Done: returns " +
                $"{forgotten}, {_old.Count} to go");
        }

        return forgotten;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"OldEntries.Clear: {_seen.Length} seen, {_old.Count} old");
        _old.Clear();
        _seen = new KeyValuePair<TKey, long>[0];
        _lookedAt = double.NegativeInfinity;
    }
}
