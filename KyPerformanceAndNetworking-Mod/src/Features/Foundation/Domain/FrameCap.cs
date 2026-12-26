// FrameCap.cs - The shortest frame that screen sync or a frame limit allows (FND-09).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>The shortest frame that screen sync or a frame limit allows (FND-09).</summary>
internal static class FrameCap
{
    private const double MsPerSecond = 1000d;

    // frames at the limit are a little uneven
    private const double Near = 1.05d;

    /// <summary>Expected outcome: milliseconds, or 0 when nothing holds the frames back.</summary>
    /// <param name="syncCount">Every how many pictures of the screen a frame is shown; 0 without screen sync.</param>
    /// <param name="refresh">Pictures of the screen per second.</param>
    /// <param name="limit">The frame limit; 0 or less without one. The game leaves it out while sync is on.</param>
    internal static double Ms(int syncCount, double refresh, int limit)
    {
        double ms = 0d;
        if (syncCount > 0 && refresh > 1d)
        {
            ms = MsPerSecond * syncCount / refresh;
        }
        else if (syncCount <= 0 && limit > 0)
        {
            ms = MsPerSecond / limit;
        }
        else
        {
            // nothing holds the frames back, or the screen does not say how fast it is
        }

        if (RuleLog.Due("FrameCap.Ms", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameCap.Ms", RuleLog.DetailSeconds,
                $"FrameCap.Ms: sync {syncCount}, screen {refresh:0.0}, limit {limit}, returns {ms:0.00}");
        }

        return ms;
    }

    /// <summary>Is the usual frame as short as the limit allows?</summary>
    internal static bool Holds(double frameMs, double capMs)
    {
        bool holds = capMs > 0d && frameMs <= capMs * Near;
        return RuleLog.Decision("FrameCap.Holds", holds);
    }
}
