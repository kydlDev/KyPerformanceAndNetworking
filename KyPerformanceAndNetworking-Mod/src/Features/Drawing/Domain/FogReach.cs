// FogReach.cs - How far can anything be seen in this fog? (REN-37)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How far can anything be seen in this fog (REN-37)? In a snowstorm above a base of 100,000 pieces the picture was
///     white, and still every wall behind the white was drawn (2026-12-27).
/// </summary>
internal static class FogReach
{
    /// <summary>Nothing is left out.</summary>
    internal const float All = 0f;

    // the logarithm of 4096: a sixteenth of the smallest step of colour a screen shows is left of a thing there
    private const float Gone = 8.318f;

    // the fog can get thinner until the next look
    private const float Margin = 1.1f;
    private const float Least = 40f;
    private const float Most = 400f;
    private const float Worth = 2f;

    /// <summary>Expected outcome: metres, or <see cref="All" /> when that is so far that it saves nothing.</summary>
    /// <param name="density">The game's number for the fog.</param>
    /// <param name="squared">Does the fog grow with the square of the distance?</param>
    internal static float Metres(float density, bool squared)
    {
        double way = squared ? Math.Sqrt(Gone) : Gone;
        double metres = density > 0f ? way / density * Margin : double.MaxValue;
        return RuleLog.Decision("FogReach.Metres", metres > Most ? All : (float)Math.Max(Least, metres));
    }

    /// <summary>Is the new distance so different that the camera must be told?</summary>
    internal static bool IsWorthIt(float before, float now)
    {
        bool switches = before > All != now > All;
        return RuleLog.Decision("FogReach.IsWorthIt", switches || Math.Abs(before - now) >= Worth);
    }
}
