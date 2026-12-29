// SolidRules.cs - Which textures have no hole, although their material looks for one (REN-24).

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>Which textures have no hole, although their material looks for one (REN-24).</summary>
internal static class SolidRules
{
    private const int Channels = 4;
    private const int Alpha = 3;
    private const float Full = 255f;

    // a card may round a value by one step
    private const float Doubt = 2f / Full;

    /// <summary>The most see-through point of a picture of red, green, blue and alpha; runs on another core.</summary>
    internal static byte Lowest(byte[] picture)
    {
        byte lowest = byte.MaxValue;
        for (int i = Alpha; i < picture.Length; i += Channels)
        {
            lowest = Math.Min(lowest, picture[i]);
        }

        return lowest;
    }

    /// <summary>Is every point drawn, whatever the material cuts away?</summary>
    internal static bool IsFull(byte lowest, float colour, float limit)
    {
        return RuleLog.Decision("SolidRules.IsFull", lowest / Full * colour > limit + Doubt);
    }
}
