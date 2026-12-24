// EncodedRecords.cs - The bytes of records that several players need, kept for a moment (NET-08).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     The bytes of records that several players need, kept for a moment (NET-08). They count only for the revision
///     they were made from. What nobody asked for during one to two periods is forgotten.
/// </summary>
/// <typeparam name="TKey">The game's ID of a record.</typeparam>
internal sealed class EncodedRecords<TKey>
{
    /// <summary>Seconds of one period.</summary>
    internal const double Period = 2d;

    /// <summary>The most bytes kept in one period.</summary>
    internal const int MostBytes = 4 * 1024 * 1024;

    private Dictionary<TKey, (uint Revision, byte[] Bytes)> _before = new();
    private int _bytes;
    private double _ends;
    private Dictionary<TKey, (uint Revision, byte[] Bytes)> _now = new();

    internal int Count => _now.Count + _before.Count;

    /// <summary>Expected outcome: true and the bytes, when exactly this revision was kept.</summary>
    internal bool TryGet(TKey record, uint revision, double now, out byte[] bytes)
    {
        Turn(now);
        bool known = _now.TryGetValue(record, out (uint Revision, byte[] Bytes) kept) && kept.Revision == revision;
        if (!known && _before.TryGetValue(record, out kept) && kept.Revision == revision)
        {
            known = true;
            Keep(record, revision, kept.Bytes, now);
        }

        bytes = known ? kept.Bytes : null;
        if (RuleLog.Due("EncodedRecords.TryGet", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodedRecords.TryGet", RuleLog.DetailSeconds,
                $"EncodedRecords.TryGet: revision {revision}, returns {known}, keeps {Count}");
        }

        return known;
    }

    internal void Keep(TKey record, uint revision, byte[] bytes, double now)
    {
        Turn(now);
        bool room = _bytes + bytes.Length <= MostBytes;
        if (room)
        {
            _bytes += bytes.Length;
            _now[record] = (revision, bytes);
        }

        if (RuleLog.Due("EncodedRecords.Keep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodedRecords.Keep", RuleLog.DetailSeconds,
                $"EncodedRecords.Keep: {bytes.Length}B, room={room}, {_bytes}B in this period");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"EncodedRecords.Clear: {Count} record(s)");
        _now.Clear();
        _before.Clear();
        _bytes = 0;
        _ends = 0d;
    }

    private void Turn(double now)
    {
        bool over = now >= _ends;
        if (over)
        {
            (_before, _now) = (_now, _before);
            _now.Clear();
            _bytes = 0;
            _ends = now + Period;
        }

        if (RuleLog.Due("EncodedRecords.Turn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodedRecords.Turn", RuleLog.DetailSeconds, $"EncodedRecords.Turn: new period={over}");
        }
    }
}
