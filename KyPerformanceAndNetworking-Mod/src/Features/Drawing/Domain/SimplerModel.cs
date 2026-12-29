// SimplerModel.cs - A model with fewer triangles (REN-33).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     A model with fewer triangles (REN-33). The space of the model is cut into cells. All points in one cell that
///     look into the same direction become one of them, and triangles without a surface fall away. The points
///     themselves stay, so colours and light still fit.
/// </summary>
internal static class SimplerModel
{
    private const float Sideways = 0.5f;

    /// <param name="points">Three numbers for each point.</param>
    /// <param name="ups">Three numbers for the direction of each point; empty when the model has none.</param>
    /// <param name="corners">Three points for each triangle.</param>
    /// <param name="cell">Metres of one cell.</param>
    internal static int[] Of(float[] points, float[] ups, int[] corners, float cell)
    {
        var first = new Dictionary<(int, int, int, int), int>();
        int[] stands = new int[points.Length / 3];
        for (int i = 0; i < stands.Length; i++)
        {
            int at = i * 3;
            (int, int, int, int) key = (In(points[at], cell), In(points[at + 1], cell), In(points[at + 2], cell),
                ups.Length == 0 ? 0 : Side(ups[at], ups[at + 1], ups[at + 2]));
            if (!first.TryGetValue(key, out stands[i]))
            {
                first[key] = stands[i] = i;
            }
        }

        var kept = new List<int>();
        for (int i = 0; i + 2 < corners.Length; i += 3)
        {
            (int a, int b, int c) = (stands[corners[i]], stands[corners[i + 1]], stands[corners[i + 2]]);
            if (a != b && b != c && a != c)
            {
                kept.AddRange(new[] { a, b, c });
            }
        }

        return RuleLog.Decision("SimplerModel.Of", kept.ToArray());
    }

    private static int In(float value, float cell)
    {
        return (int)Math.Floor(value / cell);
    }

    // one of 27 directions
    private static int Side(float x, float y, float z)
    {
        return Sign(x) * 9 + Sign(y) * 3 + Sign(z);
    }

    private static int Sign(float value)
    {
        int sign = value > Sideways ? 2 : 1;
        return value < -Sideways ? 0 : sign;
    }
}
