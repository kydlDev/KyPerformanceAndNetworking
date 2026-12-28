// Approach.cs - A figure that is not where it should be walks there instead of jumping (MOT-03).

using System;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>
///     A figure that is not where it should be walks there instead of jumping (MOT-03): a third faster than it moves,
///     and never for longer than about a second. Only a long way, a portal for example, is a jump.
/// </summary>
internal static class Approach
{
    private const float PerMetre = 0.25f;
    private const float Faster = 1.3f;
    private const float Extra = 1f;
    private const float Height = 12f;
    private const float NearJump = 6f;
    private const float FarJump = 30f;

    /// <summary>From this distance on it is placed directly: the nearer the figure, the smaller.</summary>
    internal static float JumpAt(float meters)
    {
        return RuleLog.Decision("Approach.JumpAt", Math.Min(FarJump, NearJump + meters * PerMetre));
    }

    /// <param name="drawn">Where it is drawn now.</param>
    /// <param name="wanted">Where it should be drawn.</param>
    /// <param name="speed">How fast it really moves.</param>
    /// <param name="passed">Seconds since the last frame.</param>
    /// <param name="jump">See <see cref="JumpAt" />.</param>
    internal static Spot Step(Spot drawn, Spot wanted, float speed, float passed, float jump)
    {
        Spot way = wanted - drawn;
        float length = way.Length;
        float step = Math.Max(speed * Faster + Extra, length) * passed;
        bool direct = length <= step || length > jump || Math.Abs(way.Y) > Height;
        Spot place = direct ? wanted : drawn + way * (step / length);
        if (RuleLog.Due("Approach.Step", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Approach.Step", RuleLog.DetailSeconds, $"Approach.Step: {length:0.00}m to go, " +
                                                                  $"direct={direct}");
        }

        return place;
    }
}
