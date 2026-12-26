// KeepRules.cs - How long does something stay after it went out of reach? (STR-04)

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     How long does something stay after it went out of reach (STR-04)? Who walks along the border between two zones
///     would have a whole row of zones removed and loaded again with every few steps. Who travels on does not come back
///     so soon: on a ship or a flying mount he would pull hundreds of metres of old land behind him.
/// </summary>
internal static class KeepRules
{
    /// <summary>Seconds that a thing that never moves stays.</summary>
    internal const float Seconds = 12f;

    /// <summary>So far the player may go on from where it went out of reach.</summary>
    internal const float Metres = 40f;

    /// <summary>More than this, and memory is worth more than a smooth way back.</summary>
    internal const int Most = 6000;

    /// <summary>
    ///     Is anything kept at all? Not when more than that is out of reach: then he left a large base, and going
    ///     through all of it again and again costs more than it can save.
    /// </summary>
    internal static bool MayKeep(int outOfReach)
    {
        return RuleLog.Decision("KeepRules.MayKeep", outOfReach < Most);
    }

    /// <summary>Expected outcome: false for everything that can move, and always behind a loading screen.</summary>
    internal static bool Keeps(bool still, float secondsOut, float metresOn, int kept, bool loading)
    {
        bool near = secondsOut < Seconds && metresOn < Metres;
        return RuleLog.Decision("KeepRules.Keeps", still && !loading && near && kept < Most);
    }
}
