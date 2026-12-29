// FireCrowd.cs - How bright is one fire among many, and one that is far away? (REN-40)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How bright is one fire among many, and one that is far away (REN-40; user, 2026-12-29)? The glow of all fires
///     adds up in the picture, so a base with hundreds of them is white. Up to ten shine as in the game.
/// </summary>
internal static class FireCrowd
{
    /// <summary>So many fires shine as in the game.</summary>
    internal const int Few = 10;

    /// <summary>The nearest ones keep at least so much, so that a house does not get dark.</summary>
    internal const float NearestKeep = 0.6f;

    /// <summary>With few fires a far one keeps so much of its glow: a lonely fire is a landmark.</summary>
    internal const float LonelyGlow = 0.25f;

    /// <summary>The nearest lamps that always keep their shadows.</summary>
    internal const int WithShadows = 3;

    /// <summary>Fires farther than this are off, in metres.</summary>
    internal const float Off = 150f;

    /// <summary>Up to here the wood of a fire casts its small shadow, in metres.</summary>
    internal const float WoodShadow = 15f;

    // the glow: as in the game up to 40 m, half at 100 m, nothing at 150 m
    private const float FullGlow = 40f;
    private const float HalfGlow = 100f;
    private const float Half = 0.5f;

    // the flame: as in the game up to 130 m
    private const float FullFlame = 130f;

    // weaker than this a lamp needs no shadows
    private const float LeastForShadow = 0.3f;

    /// <summary>
    ///     How much of its light a fire keeps among so many. Expected outcome: 20 -> 71 %, 40 -> 50 %, 100 -> 32 %,
    ///     1000 -> 10 %, so all together still get brighter with every fire, only slower.
    /// </summary>
    /// <param name="fires">How many burn around the player.</param>
    /// <param name="rank">0 is the nearest one.</param>
    internal static float Share(int fires, int rank)
    {
        float share = fires <= Few ? 1f : (float)Math.Sqrt((double)Few / fires);
        return RuleLog.Decision("FireCrowd.Share", rank < Few ? Math.Max(NearestKeep, share) : share);
    }

    /// <summary>How much of its glow a fire keeps at a distance.</summary>
    internal static float Glow(float metres, int fires)
    {
        float near = 1f - Half * (metres - FullGlow) / (HalfGlow - FullGlow);
        float far = Half * (Off - metres) / (Off - HalfGlow);
        float share = Math.Max(0f, Math.Min(1f, metres < HalfGlow ? near : far));
        return RuleLog.Decision("FireCrowd.Glow", fires <= Few ? Math.Max(LonelyGlow, share) : share);
    }

    /// <summary>How much of its flame is left at a distance.</summary>
    internal static float Flame(float metres, int fires)
    {
        float share = Math.Max(0f, Math.Min(1f, (Off - metres) / (Off - FullFlame)));
        return RuleLog.Decision("FireCrowd.Flame", fires <= Few ? 1f : share);
    }

    /// <summary>May its lamp cast shadows?</summary>
    internal static bool HasShadows(float share, int rank)
    {
        return RuleLog.Decision("FireCrowd.HasShadows", rank < WithShadows || share >= LeastForShadow);
    }

    /// <summary>One step towards a brightness: the whole way takes two seconds, so nothing jumps.</summary>
    internal static float Glide(float now, float to, float seconds)
    {
        float most = Math.Max(0f, seconds) * Half;
        return RuleLog.Decision("FireCrowd.Glide", now + Math.Max(-most, Math.Min(most, to - now)));
    }
}
