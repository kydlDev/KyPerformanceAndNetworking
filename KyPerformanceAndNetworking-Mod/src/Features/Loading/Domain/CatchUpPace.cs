// CatchUpPace.cs - After a loading screen the rest comes in every frame that has time for it (STR-28).

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     After a loading screen the rest comes in every frame that has time for it (STR-28). The game creates thirty
///     times a second, so with 95 frames a second two of three did nothing, and walls 64 m away came 14 seconds after
///     the screen (2026-12-27). A PC without time to spare keeps the thirty.
/// </summary>
internal sealed class CatchUpPace
{
    /// <summary>With fewer waiting objects the usual pace is enough.</summary>
    internal const int Much = 500;

    /// <summary>
    ///     More objects than this are a huge building: 60 frames a second are the least there, 90 everywhere else, and
    ///     not only on average (user, 2026-12-27).
    /// </summary>
    internal const int Huge = 50000;

    /// <summary>A frame of a huge building may take so long with it: 71 frames a second.</summary>
    internal const double GoodMs = 14d;

    /// <summary>From here on it takes less: before 60 frames a second are lost.</summary>
    internal const double LateMs = 16d;

    /// <summary>The same for everything else: before 90 frames a second are lost.</summary>
    internal const double GoodUsualMs = 9.5d;
    internal const double LateUsualMs = 10.8d;

    internal const double StartMs = 4d;
    internal const double MostMs = 8d;

    // below this thirty longer runs a second bring more
    private const double LeastMs = 2.5d;
    private const double LeastUrgentMs = 5d;
    private const double Grow = 0.25d;
    private const double Shrink = 0.8d;

    /// <summary>Off only for a comparison: then the game's thirty runs a second.</summary>
    internal static bool On { get; set; } = true;

    /// <summary>Does every frame create something?</summary>
    internal bool EveryFrame { get; private set; }

    /// <summary>The time of one run, in milliseconds.</summary>
    internal double Ms { get; private set; } = StartMs;

    /// <summary>One look before each run.</summary>
    /// <param name="frameMs">How long the last frame took.</param>
    /// <param name="much">Is much waiting, and is it a player who sees it?</param>
    /// <param name="urgent">Is something missing right beside him?</param>
    /// <param name="objects">So many are there or still to come.</param>
    internal void Look(double frameMs, bool much, bool urgent, int objects = int.MaxValue)
    {
        double good = objects > Huge ? GoodMs : GoodUsualMs;
        double late = objects > Huge ? LateMs : LateUsualMs;
        if (!much || !On)
        {
            EveryFrame = false;
            Ms = StartMs;
        }
        else if (!EveryFrame)
        {
            EveryFrame = frameMs <= good - StartMs;
            Ms = StartMs;
        }
        else if (frameMs <= good)
        {
            Ms = Math.Min(MostMs, Ms + Grow);
        }
        else if (frameMs > late)
        {
            Ms *= Shrink;
            EveryFrame = Ms >= (urgent ? LeastUrgentMs : LeastMs);
        }
        else
        {
            // just right
        }

        if (RuleLog.Due("CatchUpPace.Look", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CatchUpPace.Look", RuleLog.StatusSeconds, $"CatchUpPace.Look: frame {frameMs:0.0} ms, " +
                $"much={much}, urgent={urgent} -> every frame={EveryFrame}, {Ms:0.0} ms");
        }
    }
}
