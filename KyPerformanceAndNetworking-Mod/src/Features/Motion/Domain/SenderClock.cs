// SenderClock.cs - When was a message sent, on our own clock? (MOT-01)

using System;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>
///     When was a message sent, on our own clock (MOT-01)? The smallest difference between arrival and the sender's
///     stamp is the message that was not held up. Everything later than that is uneven arrival and is taken out. The
///     smallest difference counts for two periods, so clocks that run a little differently are followed.
/// </summary>
internal sealed class SenderClock
{
    internal const double PeriodSeconds = 15d;

    /// <summary>A jump of the difference by more than this is another clock, or a long pause.</summary>
    internal const double NewClockSeconds = 2d;

    private double _before = double.PositiveInfinity;
    private double _ends = double.NegativeInfinity;
    private double _now = double.PositiveInfinity;

    /// <summary>
    ///     Expected outcome: the time of sending on our clock, never later than <paramref name="arrived" />.
    /// </summary>
    /// <param name="stamp">Seconds on the sender's clock.</param>
    /// <param name="arrived">Seconds on our clock.</param>
    internal double Map(double stamp, double arrived)
    {
        double difference = arrived - stamp;
        double smallest = Math.Min(_before, _now);
        if (Math.Abs(difference - smallest) > NewClockSeconds)
        {
            _before = double.PositiveInfinity;
            _now = difference;
            _ends = arrived + PeriodSeconds;
        }

        if (arrived >= _ends)
        {
            _before = _now;
            _now = difference;
            _ends = arrived + PeriodSeconds;
        }

        _now = Math.Min(_now, difference);
        double sent = stamp + Math.Min(_before, _now);
        if (RuleLog.Due("SenderClock.Map", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SenderClock.Map", RuleLog.DetailSeconds, $"SenderClock.Map: arrived " +
                                                                    $"{arrived - sent:0.000}s late");
        }

        return sent;
    }
}
