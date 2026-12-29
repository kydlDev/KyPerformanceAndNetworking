// FarRings.cs - Which zones belong to the far view (REN-18).

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.FarView.Domain;

/// <summary>Which zones belong to the far view (REN-18): those outside of what the game makes, nearest first.</summary>
internal static class FarRings
{
    private const double LongestSeconds = 10d;

    /// <param name="inner">So many zones around the player are the game's.</param>
    /// <param name="outer">So many are seen at most.</param>
    internal static List<(int X, int Y)> Around(int x, int y, int inner, int outer)
    {
        var zones = new List<(int X, int Y)>();
        for (int i = -outer; i <= outer; i++)
        {
            for (int j = -outer; j <= outer; j++)
            {
                if (Math.Max(Math.Abs(i), Math.Abs(j)) > inner && i * i + j * j <= outer * outer)
                {
                    zones.Add((x + i, y + j));
                }
            }
        }

        return RuleLog.Decision("FarRings.Around",
            zones.OrderBy(one => (one.X - x) * (one.X - x) + (one.Y - y) * (one.Y - y)).ToList());
    }

    /// <summary>
    ///     A zone that came into reach keeps its far picture until everything of it stands there, ten seconds at most.
    /// </summary>
    internal static bool Stays(int missing, double seconds)
    {
        return RuleLog.Decision("FarRings.Stays", missing > 0 && seconds < LongestSeconds);
    }
}
