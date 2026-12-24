// PlayClock.cs - How far behind is a figure drawn? As little as its messages allow (MOT-02).

using System;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>
///     How far behind is a figure drawn (MOT-02)? One usual gap between two messages, and as much as they arrive
///     unevenly. The delay changes by playing a little faster or slower, never at once.
/// </summary>
internal sealed class PlayClock
{
    /// <summary>The user's limit for figures near you.</summary>
    internal const double NearLimit = 0.2d;

    private const double Least = 0.05d;
    private const double Spare = 0.02d;
    private const double LongGap = 0.5d;
    private const double Learn = 0.1d;
    private const double Forgets = 0.02d;
    private const double Faster = 0.1d;

    // so much of the difference is made up in a second
    private const double Eager = 2d;
    private const double Lost = 1d;
    private double _lastArrival = double.NegativeInfinity;
    private double _late;

    /// <summary>The time that is shown, on our clock.</summary>
    internal double Shown { get; private set; } = double.NegativeInfinity;

    /// <summary>The usual gap between two messages while it moves.</summary>
    internal double Gap { get; private set; } = 0.05d;

    internal double Delay { get; private set; } = 0.1d;

    /// <summary>How long a delay may be at a distance: far figures are told about less often.</summary>
    internal static double LimitAt(float meters)
    {
        double limit = meters switch
        {
            < 30f => NearLimit,
            < 80f => NearLimit * 2d,
            _ => NearLimit * 4d
        };
        if (RuleLog.Due("PlayClock.LimitAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayClock.LimitAt", RuleLog.DetailSeconds, $"PlayClock.LimitAt: {meters:0}m, returns " +
                                                                      $"{limit:0.0}s");
        }

        return limit;
    }

    /// <summary>A message arrived.</summary>
    /// <param name="sent">When it was sent, or the arrival when that is not known.</param>
    /// <param name="arrived">Our clock.</param>
    /// <param name="stamped">Is the time of sending known?</param>
    internal void Arrived(double sent, double arrived, bool stamped)
    {
        double gap = arrived - _lastArrival;
        _lastArrival = arrived;
        if (gap <= LongGap)
        {
            double late = stamped ? arrived - sent : Math.Abs(gap - Gap);
            Gap += (gap - Gap) * Learn;
            _late = Math.Max(late, _late - _late * Forgets);
        }

        if (RuleLog.Due("PlayClock.Arrived", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayClock.Arrived", RuleLog.DetailSeconds, $"PlayClock.Arrived: usual gap {Gap:0.000}s, " +
                                                                      $"late {_late:0.000}s");
        }
    }

    /// <summary>A frame has passed. Expected outcome: the time to show.</summary>
    internal double Advance(double now, double passed, double limit)
    {
        Delay = Math.Min(limit, Math.Max(Least, Gap + _late + Spare));
        double wanted = now - Delay;
        double off = wanted - (Shown + passed);
        double change = Math.Max(-Faster, Math.Min(Faster, off * Eager)) * passed;
        Shown = Math.Abs(off) > Lost ? wanted : Shown + passed + change;
        if (RuleLog.Due("PlayClock.Advance", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayClock.Advance", RuleLog.DetailSeconds, $"PlayClock.Advance: delay {Delay:0.000}s, off " +
                                                                      $"by {off:0.000}s");
        }

        return Shown;
    }
}
