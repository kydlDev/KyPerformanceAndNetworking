// PlantLightReach.cs - How bright is the light of a glowing plant at a distance? (REN-08)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How bright is the light of a glowing plant at a distance (REN-08)? As in the game when it is near, then it
///     fades, and far away it is off. It reaches only two metres, so nobody sees it from there.
/// </summary>
internal static class PlantLightReach
{
    internal const float Full = 10f;
    internal const float Off = 18f;

    /// <summary>1 is the light of the game, 0 is off.</summary>
    internal static float Share(float distance)
    {
        return RuleLog.Decision("PlantLightReach.Share",
            Math.Max(0f, Math.Min(1f, (Off - distance) / (Off - Full))));
    }
}
