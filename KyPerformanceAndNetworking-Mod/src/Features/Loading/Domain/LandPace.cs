// LandPace.cs - How fast do the plants of new land appear? (STR-32)

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     How fast do the plants of new land appear (STR-32)? A little in each frame, but all of them before the game
///     makes the next piece of land, because what stands there already decides where the next plants fit.
/// </summary>
internal static class LandPace
{
    /// <summary>
    ///     All plants of one piece of land are there after this time; the next one comes after 0.1 seconds.
    /// </summary>
    internal const double Seconds = 0.08d;

    /// <summary>So much of a frame is always used, in milliseconds.</summary>
    internal const double FrameMs = 2d;

    /// <summary>
    ///     Land so many zones away, or nearer, is finished at once: the player stands there or sees it closely.
    /// </summary>
    internal const int AtOnceZones = 1;

    /// <summary>May the work be spread at all?</summary>
    /// <param name="full">Is it land for this player, not only for somebody else?</param>
    /// <param name="plays">Is he in the world, and not behind a loading screen?</param>
    /// <param name="zones">How many zones away it is.</param>
    internal static bool Spreads(bool full, bool plays, int zones)
    {
        return RuleLog.Decision("LandPace.Spreads", full && plays && zones > AtOnceZones);
    }

    /// <summary>
    ///     One more kind of plant in this frame? Expected outcome: true while there is time or it is late.
    /// </summary>
    /// <param name="done">Kinds that are placed.</param>
    /// <param name="all">All kinds of this land.</param>
    /// <param name="spentMs">Milliseconds used in this frame.</param>
    /// <param name="since">Seconds since this land began.</param>
    internal static bool GoesOn(int done, int all, double spentMs, double since)
    {
        double due = Math.Ceiling(all * Math.Min(1d, since / Seconds));
        return RuleLog.Decision("LandPace.GoesOn", done < all && (spentMs < FrameMs || done < due));
    }
}
