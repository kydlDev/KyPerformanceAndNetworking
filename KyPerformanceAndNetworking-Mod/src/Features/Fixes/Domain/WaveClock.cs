// WaveClock.cs - Decides when the speed of the water under a boat can be measured (FIX-19).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Fixes.Domain;

/// <summary>What the check of a boat for a hard landing may do in this physics step.</summary>
internal enum WaveStep
{
    /// <summary>The waves have not moved since the last step: nothing can be measured.</summary>
    Wait,

    /// <summary>The waves moved as long as the boat did.</summary>
    Measure,

    /// <summary>The clock of the waves jumped: begin again from here.</summary>
    Restart
}

/// <summary>
///     Decides when the speed of the water under a boat can be measured (FIX-19). The waves move once per frame, but
///     the game measures in every physics step of 0.02 seconds. With 10 frames a second the wave of a whole frame
///     counts as the wave of one step, so it seems five times as fast, and the boat takes damage on calm water. The
///     same happens when the server corrects the clock.
/// </summary>
internal sealed class WaveClock
{
    /// <summary>Frames and physics steps do not end at the same moment, so a small difference is normal.</summary>
    internal const double NormalDifference = 0.05d;

    /// <summary>After a longer pause there is no speed to measure.</summary>
    internal const double LongestStep = 1d;

    private WaveStep _answer = WaveStep.Restart;
    private int _frame = -1;
    private double _time, _waves;

    /// <summary>Expected outcome: one measurement per frame, over the time that really passed.</summary>
    internal WaveStep Take(int frame, double time, double waves)
    {
        if (frame == _frame)
        {
            // every boat of the same physics step gets the same answer
            return RuleLog.Decision("WaveClock.Take", Exactly.Same(time, _time) ? _answer : WaveStep.Wait);
        }

        double step = time - _time;
        double moved = waves - _waves;
        bool usual = _frame >= 0 && step > 0d && step <= LongestStep && Math.Abs(moved - step) <= NormalDifference;
        _answer = usual ? WaveStep.Measure : WaveStep.Restart;
        _frame = frame;
        _time = time;
        _waves = waves;
        return RuleLog.Decision("WaveClock.Take", _answer);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"WaveClock.Clear: last step at {_time:0.00}s");
        _frame = -1;
    }
}
