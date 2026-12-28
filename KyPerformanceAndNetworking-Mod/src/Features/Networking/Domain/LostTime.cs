// LostTime.cs - How much time did the engine leave out in a slow frame? (NET-21)

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     How much time did the engine leave out in a slow frame (NET-21)? It cuts off long frames, and the world clock
///     counts only what is left.
/// </summary>
internal static class LostTime
{
    /// <summary>A longer pause is a sleeping PC, not a slow frame.</summary>
    internal const double Longest = 60d;

    /// <summary>Expected outcome: 0 for a normal frame, and when time runs slower on purpose or stands still.</summary>
    internal static double Of(double real, double counted, double timeScale)
    {
        double lost = Exactly.Same(timeScale, 1d) && real <= Longest ? Math.Max(0d, real - counted) : 0d;
        if (RuleLog.Due("LostTime.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LostTime.Of", RuleLog.DetailSeconds,
                $"LostTime.Of: real {real:0.000}s, counted {counted:0.000}s, returns {lost:0.000}");
        }

        return lost;
    }
}
