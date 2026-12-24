// ZoneLog.cs - What changed in one zone lately, and how often (FND-01).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     What changed in one zone lately, and how often (FND-01). A reader remembers the number of changes he has seen.
///     When more came since than the zone remembers, he has to look at the whole zone once.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class ZoneLog<T>
{
    /// <summary>So many changes are remembered.</summary>
    internal const int Remembered = 512;

    private readonly List<T> _last = new();

    /// <summary>All changes since the zone is watched.</summary>
    internal long Revision { get; private set; }

    /// <summary>How many read it.</summary>
    internal int Readers { get; set; }

    /// <summary>Something about this record changed: made, moved here, new values or a new owner.</summary>
    internal void Note(T record)
    {
        int place = (int)(Revision % Remembered);
        if (place < _last.Count)
        {
            _last[place] = record;
        }
        else
        {
            _last.Add(record);
        }

        Revision++;
        if (RuleLog.Due("ZoneLog.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneLog.Note", RuleLog.DetailSeconds, $"ZoneLog.Note: change {Revision}");
        }
    }

    /// <summary>
    ///     Adds what changed after the given number. Expected outcome: false when that is more than the zone remembers;
    ///     then nothing is added. A record that changed twice is there twice.
    /// </summary>
    internal bool Read(long seen, List<T> changed)
    {
        bool covered = seen >= 0L && Revision - seen <= Remembered;
        for (long i = seen; covered && i < Revision; i++)
        {
            changed.Add(_last[(int)(i % Remembered)]);
        }

        if (RuleLog.Due("ZoneLog.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneLog.Read", RuleLog.DetailSeconds,
                $"ZoneLog.Read: from {seen} to {Revision}, returns {covered}");
        }

        return covered;
    }
}
