// SmokeLimit.cs - May a fire make one more puff of smoke? (SIM-28)

namespace KyPerformanceAndNetworking.Features.Ambience.Domain;

/// <summary>
///     May a fire make one more puff of smoke (SIM-28)? The game allows a hundred and lets the oldest fade for every
///     new one, but a fading puff is a solid body for three more seconds and is not counted. A thousand fires make two
///     thousand a second: six thousand bodies push each other, and physics takes most of a frame.
/// </summary>
internal static class SmokeLimit
{
    /// <summary>Fifty fires close to the player reach it: a hundred puffs and three seconds of fading ones.</summary>
    internal const int Most = 400;

    /// <param name="alive">All puffs, also the fading ones.</param>
    internal static bool MayMakeOne(int alive)
    {
        return RuleLog.Decision("SmokeLimit.MayMakeOne", alive < Most);
    }
}
