// PointMerge.cs - Points that lie close together become one, in the game's order (STR-20).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Points that lie close together become one, in the game's order (STR-20). The game calculates a root for every
///     pair of ten thousand points; here only pairs that can be the nearest get one.
/// </summary>
internal static class PointMerge
{
    // a pair this much further away than the best one is not nearer after rounding
    private const double Margin = 1.0001d;

    // the game's own "the same point"
    private const float Same = 9.9999994E-11f;
    private const float Nowhere = 99999f;

    /// <param name="east">The points; the lists are used up.</param>
    /// <param name="north">The points; the lists are used up.</param>
    /// <param name="range">Points nearer than this become one.</param>
    /// <param name="distance">The game's own distance of two points.</param>
    internal static List<(float East, float North)> Merge(float[] east, float[] north, float range,
        Func<float, float, float, float, float> distance)
    {
        var merged = new List<(float East, float North)>();
        int first = 0;
        int end = east.Length;
        while (first < end)
        {
            (float East, float North) at = (east[first], north[first]);
            first++;
            int near = Nearest((east, north), (first, end), at, range, distance);
            while (near >= 0)
            {
                at = ((at.East + east[near]) * Units.Half, (at.North + north[near]) * Units.Half);
                end--;
                east[near] = east[end];
                north[near] = north[end];
                near = Nearest((east, north), (first, end), at, range, distance);
            }

            merged.Add(at);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PointMerge.Merge: {east.Length} point(s), returns {merged.Count}");
        }

        return merged;
    }

    private static int Nearest((float[] East, float[] North) points, (int First, int End) open,
        (float East, float North) at, float range, Func<float, float, float, float, float> distance)
    {
        int nearest = -1;
        float best = Nowhere;
        double limit = range * range * Margin;
        for (int i = open.First; i < open.End; i++)
        {
            float east = points.East[i] - at.East;
            float north = points.North[i] - at.North;
            float square = east * east + north * north;
            if (square <= limit && square >= Same)
            {
                float metres = distance(at.East, at.North, points.East[i], points.North[i]);
                if (metres < range && metres < best)
                {
                    nearest = i;
                    best = metres;
                    limit = (double)metres * metres * Margin;
                }
            }
        }

        return RuleLog.Decision("PointMerge.Nearest", nearest);
    }
}
