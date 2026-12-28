// FirstOnes.cs - Puts only the first few thousand of a long list in order (STR-02).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Puts only the first few thousand of a long list in order (STR-02). The game sorts all thirty thousand pieces of
///     a base thirty times a second and then creates a handful of them.
/// </summary>
internal static class FirstOnes
{
    /// <summary>More than one run can ever create, with room for those whose ground is not ready yet.</summary>
    internal const int Few = 2000;

    /// <summary>
    ///     Expected outcome: the first <paramref name="few" /> are the ones that belong there, in order; the rest
    ///     follows in any order, and nothing is lost.
    /// </summary>
    internal static void Sort<T>(List<T> all, int few, Comparison<T> compare)
    {
        bool isLong = all.Count > few * 2;
        if (isLong)
        {
            Part(all, few, compare);
            all.Sort(0, few, Comparer<T>.Create(compare));
        }
        else
        {
            all.Sort(compare);
        }

        if (RuleLog.Due("FirstOnes.Sort", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FirstOnes.Sort", RuleLog.DetailSeconds, $"FirstOnes.Sort: {all.Count}, only the first " +
                                                                   $"{few}={isLong}");
        }
    }

    // the smaller ones go to the left, the larger ones to the right; returns where the right side begins and the left
    // ends
    private static (int Right, int Left) Split<T>(List<T> all, (int Low, int High) part, Comparison<T> compare)
    {
        T middle = all[part.Low + (part.High - part.Low) / 2];
        int i = part.Low;
        int j = part.High;
        while (i <= j)
        {
            while (compare(all[i], middle) < 0)
            {
                i++;
            }

            while (compare(all[j], middle) > 0)
            {
                j--;
            }

            if (i <= j)
            {
                (all[i], all[j]) = (all[j], all[i]);
                i++;
                j--;
            }
        }

        return RuleLog.Decision("FirstOnes.Split", (i, j));
    }

    // quickselect: after it, everything before the place belongs before it
    private static void Part<T>(List<T> all, int place, Comparison<T> compare)
    {
        int low = 0;
        int high = all.Count - 1;
        while (low < high)
        {
            (int i, int j) = Split(all, (low, high), compare);

            // the place lies left of both, right of both, or between them, where all are equal
            if (place <= j)
            {
                high = j;
            }
            else if (place >= i)
            {
                low = i;
            }
            else
            {
                low = high;
            }
        }

        if (RuleLog.Due("FirstOnes.Part", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FirstOnes.Part", RuleLog.DetailSeconds, $"FirstOnes.Part: {all.Count} at {place}");
        }
    }
}
