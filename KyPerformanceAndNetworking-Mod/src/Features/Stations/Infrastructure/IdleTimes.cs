// IdleTimes.cs - Until when did a station have nothing to do? (SIM-17)

using System;
using System.Collections.Generic;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Stations.Infrastructure;

/// <summary>
///     Until when did a station have nothing to do (SIM-17)? The time in its record is up to half a minute old while it
///     rests. When it gets work, that time must not count as working time.
/// </summary>
internal static class IdleTimes
{
    private static readonly Dictionary<ZDOID, long> Until = new();

    /// <summary>It was looked at and had nothing to do.</summary>
    internal static void Note(ZDO record)
    {
        Until[record.m_uid] = ZNet.instance.GetTime().Ticks;

        if (RuleLog.Due("IdleTimes.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IdleTimes.Note", RuleLog.DetailSeconds, $"IdleTimes.Note: {record.m_uid}, {Until.Count} " +
                                                                   $"known");
        }
    }

    /// <summary>It has work now. Expected outcome: its record says that the work begins where the rest ended.</summary>
    internal static void End(ZDO record)
    {
        bool rested = Until.TryGetValue(record.m_uid, out long until);
        if (rested)
        {
            record.Set(ZDOVars.s_startTime, until);
            Until.Remove(record.m_uid);
        }

        if (RuleLog.Due("IdleTimes.End", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IdleTimes.End", RuleLog.DetailSeconds, $"IdleTimes.End: {record.m_uid}, rested={rested}");
        }
    }

    /// <summary>Seconds since the time in the record.</summary>
    internal static double Since(ZDO record, int field)
    {
        long now = ZNet.instance.GetTime().Ticks;
        double since = new TimeSpan(now - record.GetLong(field, now)).TotalSeconds;
        if (RuleLog.Due("IdleTimes.Since", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IdleTimes.Since", RuleLog.DetailSeconds, $"IdleTimes.Since: {record.m_uid}, returns " +
                                                                    $"{since:0.0}s");
        }

        return since;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"IdleTimes.Forget: {Until.Count} station(s)");
        Until.Clear();
    }
}
