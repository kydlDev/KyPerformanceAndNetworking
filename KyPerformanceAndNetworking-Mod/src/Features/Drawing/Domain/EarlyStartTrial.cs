// EarlyStartTrial.cs - Is it faster to start the next frame early on this PC, here and now? (REN-13)

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Is it faster to start the next frame early on this PC, here and now (REN-13)? It only helps while the processor
///     is what limits the frame rate. So both ways are tried for some frames, the faster one stays, and after a minute
///     they are tried again.
/// </summary>
internal sealed class EarlyStartTrial
{
    /// <summary>So many frames are measured for each way.</summary>
    internal const int Frames = 40;

    /// <summary>The first frames after a change do not count.</summary>
    internal const int Settling = 6;

    internal const double SecondsUntilNext = 60d;

    // less than that is no gain but chance
    private const double LeastGain = 0.03d;
    private readonly List<double> _early = new();
    private readonly List<double> _usual = new();
    private int _left = Settling;
    private double _nextAt;
    private bool _trying = true;

    /// <summary>
    ///     The usual frame in milliseconds when it starts early, from the last trial; 0 before the first.
    /// </summary>
    internal double EarlyMs { get; private set; }

    /// <summary>The usual frame in milliseconds the way the game does it.</summary>
    internal double UsualMs { get; private set; }

    /// <summary>Does the next frame start early now?</summary>
    internal bool IsEarly { get; private set; }

    /// <summary>One frame is over. Expected outcome: whether the next one starts early.</summary>
    /// <param name="milliseconds">How long the frame took.</param>
    /// <param name="now">The time in seconds.</param>
    internal bool Frame(double milliseconds, double now)
    {
        if (_trying && _left > 0)
        {
            _left--;
        }
        else if (_trying)
        {
            Measure(milliseconds, now);
        }
        else if (now >= _nextAt)
        {
            Begin();
        }
        else
        {
            // the faster way goes on
        }

        return RuleLog.Decision("EarlyStartTrial.Frame", IsEarly);
    }

    private void Begin()
    {
        _early.Clear();
        _usual.Clear();
        _trying = true;
        _left = Settling;
        IsEarly = false;
        RuleLog.Verbose($"EarlyStartTrial.Begin: last time {UsualMs:0.00}ms usual, {EarlyMs:0.00}ms early");
    }

    private void Measure(double milliseconds, double now)
    {
        List<double> frames = IsEarly ? _early : _usual;
        frames.Add(milliseconds);
        if (frames.Count >= Frames && !IsEarly)
        {
            IsEarly = true;
            _left = Settling;
        }
        else if (frames.Count >= Frames)
        {
            UsualMs = Middle(_usual);
            EarlyMs = Middle(_early);
            IsEarly = EarlyMs < UsualMs * (1d - LeastGain);
            _trying = false;
            _nextAt = now + SecondsUntilNext;
        }
        else
        {
            // more frames are needed
        }

        if (RuleLog.Due("EarlyStartTrial.Measure", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EarlyStartTrial.Measure", RuleLog.DetailSeconds, $"EarlyStartTrial.Measure: " +
                                                                            $"early={IsEarly}");
        }
    }

    // the middle one of all, so a single long frame does not decide
    private static double Middle(List<double> frames)
    {
        frames.Sort();
        return RuleLog.Decision("EarlyStartTrial.Middle", frames[frames.Count / Units.Twice]);
    }
}
