// MapBits.cs - The explored map as the character file wants it: one byte for every point (SAV-04).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Saving.Domain;

/// <summary>The explored map as the character file wants it: one byte for every point (SAV-04).</summary>
internal static class MapBits
{
    private const int BitsPerNumber = 32;

    /// <summary>Writes 32 points per number into the file's bytes, from the given place on.</summary>
    internal static void Spread(int[] bits, int points, byte[] target, int from)
    {
        Array.Clear(target, from, points);
        int set = 0;
        for (int i = 0; i < bits.Length; i++)
        {
            uint number = (uint)bits[i];

            // most of a map is not explored
            for (int k = (i * BitsPerNumber) + from; number != 0u; k++)
            {
                target[k] = (byte)(number & 1u);
                set += target[k];
                number >>= 1;
            }
        }

        RuleLog.Verbose($"MapBits.Spread: {set} of {points} points");
    }

    internal static bool Same(int[] left, int[] right)
    {
        bool same = left.Length == right.Length;
        for (int i = 0; same && i < left.Length; i++)
        {
            same = left[i] == right[i];
        }

        RuleLog.Verbose($"MapBits.Same: returns {same}");
        return same;
    }
}
