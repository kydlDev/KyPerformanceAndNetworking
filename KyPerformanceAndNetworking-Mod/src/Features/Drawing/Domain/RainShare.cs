// RainShare.cs - How much of the rain and snow is made while the player is in a house? (REN-27)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How much of the rain and snow is made while the player is in a house (REN-27)? It changes slowly, so nobody sees
///     a step when he goes through a door.
/// </summary>
internal static class RainShare
{
    /// <summary>The rain of the game.</summary>
    internal const float All = 1f;

    private const float PerSecond = 0.5f;
    private const float Whole = 100f;

    /// <summary>
    ///     The share after some time. Expected outcome: closer to what the place asks for, never past it.
    /// </summary>
    /// <param name="now">The share so far, 0 to 1.</param>
    /// <param name="sheltered">Is the player in a house?</param>
    /// <param name="percent">How much he wants to see there, 0 to 100.</param>
    /// <param name="seconds">The time since the last look.</param>
    internal static float Next(float now, bool sheltered, int percent, float seconds)
    {
        float wanted = sheltered ? percent / Whole : All;
        float step = PerSecond * seconds;
        float result = Math.Abs(wanted - now) <= step ? wanted : now + Math.Sign(wanted - now) * step;
        return RuleLog.Decision("RainShare.Next", result);
    }
}
