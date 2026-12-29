// LateHit.cs - A blow that was on its way for a moment: was it blocked or dodged when it was dealt? (OWN-12)

using System;

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>
///     A blow that was on its way for a moment: was it blocked or dodged when it was dealt (OWN-12)? Only ever better
///     for the one who is hit, and never by more than the longest delay that counts.
/// </summary>
internal static class LateHit
{
    /// <summary>The longest delay that counts, in seconds.</summary>
    internal const float Longest = 0.2f;

    private const double MsPerSecond = 1000d;

    /// <summary>
    ///     The delay that counts. Expected outcome: 0 for blows of players and of creatures that run here.
    /// </summary>
    /// <param name="ofCreature">Does the blow come from a creature?</param>
    /// <param name="runsElsewhere">Does another PC run it?</param>
    /// <param name="wayMs">There and back to the server, in milliseconds.</param>
    internal static float Delay(bool ofCreature, bool runsElsewhere, double wayMs)
    {
        bool counts = ofCreature && runsElsewhere && !double.IsNaN(wayMs);
        return RuleLog.Decision("LateHit.Delay",
            counts ? Math.Max(0f, Math.Min(Longest, (float)(wayMs / MsPerSecond))) : 0f);
    }

    /// <summary>
    ///     How long the shield was up when the blow was dealt. Expected outcome: the game's own number when it is not
    ///     up.
    /// </summary>
    internal static float ShieldUp(float seconds, float delay)
    {
        return RuleLog.Decision("LateHit.ShieldUp", seconds < 0f ? seconds : Math.Max(0f, seconds - delay));
    }

    /// <summary>Was he in the middle of a dodge when the blow was dealt?</summary>
    /// <param name="sinceDodge">Seconds since the end of the part of a dodge in which nothing hits.</param>
    /// <param name="delay">Seconds the blow was on its way.</param>
    internal static bool WasDodged(double sinceDodge, float delay)
    {
        return RuleLog.Decision("LateHit.WasDodged", delay > 0f && sinceDodge >= 0d && sinceDodge <= delay);
    }
}
