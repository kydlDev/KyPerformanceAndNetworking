// ClockEase.cs - A player's world clock follows the server's without a jump (NET-21).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     A player's world clock follows the server's without a jump (NET-21). A small difference is spread over two
///     seconds, a large one counts at once. The clock never stands still or goes back while it is spread.
/// </summary>
internal sealed class ClockEase
{
    /// <summary>Up to this difference, in seconds, nobody should see a jump.</summary>
    internal const double Small = 1d;

    private const double SpreadSeconds = 2d;
    private const double MostPerSecond = 0.5d;

    private double _owed;

    /// <summary>The server's time came in. Expected outcome: what counts at once.</summary>
    internal double Heard(double server, double own)
    {
        double difference = server - own;
        bool small = Math.Abs(difference) <= Small;
        _owed = small ? difference : 0d;
        double now = small ? 0d : difference;
        if (RuleLog.Due("ClockEase.Heard", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClockEase.Heard", RuleLog.DetailSeconds,
                $"ClockEase.Heard: difference {difference:0.000}s, returns {now:0.000}");
        }

        return now;
    }

    /// <summary>The part of the difference for this step.</summary>
    internal double Step(double seconds)
    {
        double part = _owed / SpreadSeconds * seconds;
        double most = MostPerSecond * seconds;
        // the last bit goes in one piece, it is far below one step
        double step = Math.Abs(_owed) < 1e-4d ? _owed : Math.Max(-most, Math.Min(most, part));
        _owed -= step;
        if (RuleLog.Due("ClockEase.Step", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClockEase.Step", RuleLog.DetailSeconds, $"ClockEase.Step: {step:0.0000}s, left " +
                                                                   $"{_owed:0.000}s");
        }

        return step;
    }

    internal void Clear()
    {
        if (RuleLog.Due("ClockEase.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClockEase.Clear", RuleLog.DetailSeconds, $"ClockEase.Clear: {_owed:0.000}s owed");
        }

        _owed = 0d;
    }
}
