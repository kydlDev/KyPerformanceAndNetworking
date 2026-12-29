// RefreshMemory.cs - Remembers per object which data it showed last, so unchanged objects can be left out.

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Remembers per object which data it showed last, so unchanged objects can be left out. After a change the object
///     is refreshed for the settle time, because some values glide to their target. A full refresh follows at least
///     once per interval, which repairs whatever somebody else changed.
/// </summary>
internal sealed class RefreshMemory
{
    // object numbers are never used twice in a session: the table starts again before it grows without end
    private const int MostObjects = 50000;

    // spreads the full refresh of many objects over the interval
    private const int Slots = 16;

    private readonly double _interval;
    private readonly Dictionary<int, Entry> _seen = new();
    private readonly double _settle;

    internal RefreshMemory(double interval, double settle)
    {
        _interval = interval;
        _settle = settle;
        RuleLog.Verbose($"RefreshMemory: interval={interval}s, settle={settle}s");
    }

    internal int Count => _seen.Count;

    /// <summary>
    ///     Must the object be refreshed now? Expected outcome: true for a new or changed object, while it settles, and
    ///     once per interval; the answer true is remembered as done.
    /// </summary>
    internal bool IsDue(int id, uint revision, double now)
    {
        bool known = _seen.TryGetValue(id, out Entry last);
        bool changed = !known || last.Revision != revision;
        double settledAt = changed ? now + _settle : last.SettledAt;
        bool due = changed || now < settledAt || now >= last.FullAt;
        if (due)
        {
            if (_seen.Count >= MostObjects)
            {
                _seen.Clear();
            }

            double spread = known ? 0d : _interval * (id & (Slots - 1)) / Slots;
            _seen[id] = new Entry(revision, settledAt, now + _interval + spread);
        }

        if (RuleLog.Due("RefreshMemory.IsDue", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RefreshMemory.IsDue", RuleLog.DetailSeconds,
                $"RefreshMemory.IsDue: id={id}, revision={revision}, changed={changed} -> {due}, known={_seen.Count}");
        }

        return due;
    }

    /// <summary>Forgets every object (the world was left).</summary>
    internal void Clear()
    {
        RuleLog.Verbose($"RefreshMemory.Clear: forgets {_seen.Count} object(s)");
        _seen.Clear();
    }

    private readonly record struct Entry
    {
        internal Entry(uint revision, double settledAt, double fullAt)
        {
            Revision = revision;
            SettledAt = settledAt;
            FullAt = fullAt;
            if (RuleLog.Due("RefreshMemory.Entry", RuleLog.DetailSeconds))
            {
                RuleLog.Every("RefreshMemory.Entry", RuleLog.DetailSeconds,
                    $"RefreshMemory.Entry: revision={revision}, settled at={settledAt:0.0}s, full at={fullAt:0.0}s");
            }
        }

        internal uint Revision { get; }

        internal double SettledAt { get; }

        internal double FullAt { get; }
    }
}
