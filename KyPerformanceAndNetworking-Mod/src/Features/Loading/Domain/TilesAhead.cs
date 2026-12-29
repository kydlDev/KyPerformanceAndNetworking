// TilesAhead.cs - Which tiles of ground a traveller needs next (STR-13).

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>Which tiles of ground a traveller needs next (STR-13).</summary>
internal static class TilesAhead
{
    internal const int OnTheWay = 6;
    private const float LeastSpeed = 5f;

    /// <summary>
    ///     The next tiles just outside of his reach, those ahead of him first; none when he hardly moves.
    /// </summary>
    /// <param name="x">His zone.</param>
    /// <param name="y">His zone.</param>
    /// <param name="reach">So many zones around him are loaded.</param>
    /// <param name="east">His speed in metres a second.</param>
    /// <param name="north">His speed in metres a second.</param>
    internal static List<(int X, int Y)> Of(int x, int y, int reach, float east, float north)
    {
        var tiles = new List<(int X, int Y)>();
        double speed = Math.Sqrt(east * east + north * north);
        for (int i = -reach - 1; speed >= LeastSpeed && i <= reach + 1; i++)
        {
            for (int j = -reach - 1; j <= reach + 1; j++)
            {
                if (Math.Max(Math.Abs(i), Math.Abs(j)) == reach + 1 && i * east + j * north > 0f)
                {
                    tiles.Add((x + i, y + j));
                }
            }
        }

        return RuleLog.Decision("TilesAhead.Of",
            tiles.OrderByDescending(one => (one.X - x) * east + (one.Y - y) * north).Take(OnTheWay).ToList());
    }
}
