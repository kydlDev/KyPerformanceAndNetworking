// HelperCount.cs - How many threads may help the game's own one? (FND-07, STR-08)

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     How many threads may help the game's own one (FND-07, STR-08)? The game, the graphics driver and the engine's
///     own workers need cores too, so a PC with four or fewer gets none.
/// </summary>
internal static class HelperCount
{
    /// <summary>More of them would only wait for each other.</summary>
    internal const int Most = 3;

    private const int Few = 4;

    /// <param name="cores">What the PC can do at the same time.</param>
    internal static int Of(int cores)
    {
        return RuleLog.Decision("HelperCount.Of", cores <= Few ? 0 : Math.Min(Most, cores / Few));
    }
}
