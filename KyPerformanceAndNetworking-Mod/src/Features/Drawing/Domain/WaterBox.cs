// WaterBox.cs - How high can the waves of a piece of water be, and is all of it below the ground? (REN-31)

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How high can the waves of a piece of water be, and is all of it below the ground (REN-31)? The game gives water
///     a very tall box, so every lamp above it is drawn on it again, also in the middle of the land.
/// </summary>
internal static class WaterBox
{
    /// <summary>For ships' waves and rounding, in metres.</summary>
    internal const float Reserve = 3f;

    // the ten waves of the game, one above the other, at the strongest wind; each goes from -0.2 to 0.8 of its height
    private const float AllWaves = 23.3f;
    private const float UpShare = 0.8f;
    private const float DownShare = 0.2f;

    // so deep the waves have their full height
    private const float FullDepth = 10f;

    /// <summary>Metres above and below the still water.</summary>
    /// <param name="depths">Depth of the water at the corners, in metres; 0 on land.</param>
    internal static (float Up, float Down) Waves(IReadOnlyList<float> depths)
    {
        float deepest = 0f;
        foreach (float depth in depths)
        {
            deepest = Math.Max(deepest, depth);
        }

        float share = Math.Min(1f, deepest / FullDepth);
        return RuleLog.Decision("WaterBox.Waves", (AllWaves * UpShare * share + Reserve,
            AllWaves * DownShare * share + Reserve));
    }

    /// <summary>
    ///     Is all of it below the ground? Expected outcome: false as soon as one point of the ground is not surely
    ///     above the waves, for example where somebody digs, and while the ground is not known.
    /// </summary>
    internal static bool IsBuried(IReadOnlyList<float> ground, float groundBase, float water, float up)
    {
        bool buried = ground.Count > 0;
        for (int i = 0; buried && i < ground.Count; i++)
        {
            buried = ground[i] + groundBase > water + up;
        }

        return RuleLog.Decision("WaterBox.IsBuried", buried);
    }
}
