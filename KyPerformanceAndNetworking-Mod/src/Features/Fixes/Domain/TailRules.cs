// TailRules.cs - Long bodies follow by time instead of by frame (FIX-26).

using System;

namespace KyPerformanceAndNetworking.Features.Fixes.Domain;

/// <summary>Long bodies follow by time instead of by frame (FIX-26).</summary>
internal static class TailRules
{
    // the frame rate at which the game's own value looks right
    private const double Usual = 60d;

    // after a freeze the tail does not jump
    private const double LongestFrame = 0.1d;

    /// <summary>
    ///     The part of the way a segment goes in one frame. Expected outcome: the game's own part at 60 frames a
    ///     second, and after the same time the same place at any other frame rate.
    /// </summary>
    internal static float PartOfWay(float perFrame, float frameSeconds)
    {
        // Stryker disable once Equality : at exactly 0 and 1 the formula gives the same number
        float result = perFrame is <= 0f or >= 1f
            ? perFrame
            : (float)(1d - Math.Pow(1d - perFrame, Math.Min(LongestFrame, frameSeconds) * Usual));
        return RuleLog.Decision("TailRules.PartOfWay", result);
    }
}
