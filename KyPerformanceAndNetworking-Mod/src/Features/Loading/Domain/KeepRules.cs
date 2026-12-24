// KeepRules.cs - How long does something stay after it went out of reach? (STR-04)

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     How long does something stay after it went out of reach (STR-04)? Who walks along the border between two zones
///     would have a whole row of zones removed and loaded again with every few steps.
/// </summary>
internal static class KeepRules
{
    /// <summary>Seconds that a thing that never moves stays.</summary>
    internal const float Seconds = 12f;

    /// <summary>More than this, and memory is worth more than a smooth way back.</summary>
    internal const int Most = 6000;

    /// <summary>Expected outcome: false for everything that can move, and always behind a loading screen.</summary>
    internal static bool Keeps(bool still, float secondsOut, int kept, bool loading)
    {
        return RuleLog.Decision("KeepRules.Keeps", still && !loading && secondsOut < Seconds && kept < Most);
    }
}
