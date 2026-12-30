// HazeRules.cs - Fewer clouds of storm haze, each a little denser, so that the storm looks as thick (REN-34).

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Fewer clouds of storm haze, each a little denser, so that the storm looks as thick (REN-34). The clouds are up
///     to 32 m wide and lie over each other, so the graphics card draws the whole screen many times for them.
/// </summary>
internal static class HazeRules
{
    /// <summary>All clouds of the game.</summary>
    internal const int All = 100;

    // smaller particles are snowflakes and drops: they cost next to nothing
    internal const float LeastSize = 8f;

    // a small layer counts too, or the slider leaves more than it says (test slider-storm-haze)
    private const int LeastCount = 1;
    private const float Densest = 0.95f;

    internal static bool IsHaze(float largestSize, int most)
    {
        return RuleLog.Decision("HazeRules.IsHaze", largestSize >= LeastSize && most >= LeastCount);
    }

    /// <summary>How many clouds there are at the most.</summary>
    internal static int Count(int usual, int percent)
    {
        int count = percent >= All ? usual : Math.Max(1, usual * Math.Max(0, percent) / All);
        return RuleLog.Decision("HazeRules.Count", count);
    }

    /// <summary>
    ///     How dense a cloud must be, so that fewer of them hide as much together. Expected outcome: never less than
    ///     usual, and the usual value when all of them are there.
    /// </summary>
    internal static float Density(float usual, int percent)
    {
        double share = Math.Max(1, Math.Min(All, percent)) / (double)All;
        float dense = (float)(1d - Math.Pow(1d - Math.Min(usual, 1f), 1d / share));
        float result = percent >= All ? usual : Math.Max(usual, Math.Min(Densest, dense));
        return RuleLog.Decision("HazeRules.Density", result);
    }
}
