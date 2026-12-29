// ZoneShare.cs - How many records of the ownership pass are looked at in one frame (OWN-18).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>How many records of the ownership pass are looked at in one frame (OWN-18).</summary>
internal static class ZoneShare
{
    /// <summary>With more records around a player his turn is done zone by zone.</summary>
    internal const int Many = 5000;

    /// <summary>A frame looks at so many in any case, about 0.3 ms.</summary>
    internal const int Fewest = 2000;

    /// <summary>Expected outcome: everything that waits is done in a second, however many players there are.</summary>
    internal static int PerFrame(int waiting, double frameSeconds)
    {
        // Stryker disable once Arithmetic : a round is one second, so times and divided by are the same
        int result = Math.Max(Fewest, (int)Math.Ceiling(waiting * frameSeconds / OneByOne<int>.RoundSeconds));
        return RuleLog.Decision("ZoneShare.PerFrame", result);
    }
}
