// PictureShare.cs - How large is something in the picture, and is that worth drawing? (BIO-02, BIO-03)

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>How large is something in the picture, and is that worth drawing (BIO-02, BIO-03)?</summary>
internal static class PictureShare
{
    /// <summary>One and a half points of a picture that is 1080 points high.</summary>
    internal const float Tiny = 0.0014f;

    /// <summary>Particles smaller than this are a small spot, about 20 points of 1080.</summary>
    internal const float Spot = 0.018f;

    // it must grow by so much before it is drawn again, so nothing blinks at the border
    private const float Back = 1.25f;
    private const float Nearest = 1f;

    /// <summary>Expected outcome: its height as a part of the picture's height.</summary>
    /// <param name="size">Its largest side, in metres.</param>
    /// <param name="distance">In metres.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    internal static float Of(float size, float distance, float tangent)
    {
        return RuleLog.Decision("PictureShare.Of", size / (Units.Twice * Math.Max(Nearest, distance) * tangent));
    }

    /// <summary>Expected outcome: true when it may be left out.</summary>
    internal static bool MayGo(bool gone, float share, float limit)
    {
        bool may = share < (gone ? limit * Back : limit);
        if (RuleLog.Due("PictureShare.MayGo", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PictureShare.MayGo", RuleLog.DetailSeconds, $"PictureShare.MayGo: gone={gone}, share " +
                                                                       $"{share:0.0000} of {limit:0.0000}, returns " +
                                                                       $"{may}");
        }

        return may;
    }
}
