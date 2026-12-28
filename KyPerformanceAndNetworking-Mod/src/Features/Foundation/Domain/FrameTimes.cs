// FrameTimes.cs - How long the frames of the last minute took: the usual one and the bad ones (FND-08).

using System;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     How long the frames of the last minute took: the usual one and the bad ones (FND-08). The average hides stutter,
///     so the worst hundredth is told too.
/// </summary>
internal sealed class FrameTimes
{
    private const double WorstHundredth = 0.99d;

    /// <summary>A minute at 240 frames a second; with more frames the oldest are forgotten.</summary>
    internal const int Most = 14400;

    private readonly float[] _times = new float[Most];
    private int _count;

    /// <summary>Only a store into an array: this runs in every frame.</summary>
    internal void Add(float milliseconds)
    {
        _times[_count % Most] = milliseconds;
        _count++;

        if (RuleLog.Due("FrameTimes.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameTimes.Add", RuleLog.DetailSeconds, $"FrameTimes.Add: {milliseconds:0.0} ms, {_count} " +
                                                                   $"frame(s)");
        }
    }

    /// <summary>The numbers since the last call; they start again.</summary>
    internal (int Frames, float Usual, float WorstHundredth, float Worst) Take()
    {
        int known = Math.Min(_count, Most);
        float[] sorted = new float[known];
        Array.Copy(_times, sorted, known);
        Array.Sort(sorted);
        _count = 0;
        RuleLog.Verbose($"FrameTimes.Take: {known} frame(s)");
        return known == 0
            ? default
            : (known, sorted[known / Units.Twice], sorted[(int)(known * WorstHundredth)], sorted[known - 1]);
    }
}
