// SmokeLimit.cs - May a fire make one more puff of smoke? (SIM-28)

namespace KyPerformanceAndNetworking.Features.Ambience.Domain;

/// <summary>
///     May a fire make one more puff of smoke (SIM-28)? The game allows a hundred and lets the oldest fade for every
///     new one, but a fading puff is a solid body for three more seconds and is not counted. A thousand fires make two
///     thousand a second: six thousand bodies push each other, and physics takes most of a frame.
/// </summary>
internal static class SmokeLimit
{
    /// <summary>
    ///     The hundred puffs the game allows and as many that fade (user 2026-12-25). About 17 fires reach it.
    /// </summary>
    internal const int Most = 200;

    /// <summary>The puffs the game itself keeps; with fewer nothing is changed.</summary>
    internal const int Usual = 100;

    /// <summary>
    ///     Does a puff that begins to fade stay solid? Expected outcome: false only where the game makes room for new
    ///     smoke; then about a hundred solid puffs are left, as many as the game wants.
    /// </summary>
    /// <param name="alive">All puffs, also the fading ones.</param>
    internal static bool StaysSolid(int alive)
    {
        return RuleLog.Decision("SmokeLimit.StaysSolid", alive <= Usual);
    }

    /// <param name="alive">All puffs, also the fading ones.</param>
    internal static bool MayMakeOne(int alive)
    {
        return RuleLog.Decision("SmokeLimit.MayMakeOne", alive < Most);
    }
}
