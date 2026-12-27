// CatchUpPace.cs - What is missing beside the player comes in small parts in every frame (STR-28).

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     What is missing beside the player comes in small parts in every frame (STR-28). The game creates thirty times a
///     second; to be as fast as needed each of these runs took 12 ms, and the first seconds after a loading screen had
///     34 to 50 frames a second (2026-12-27). The same time spread over all frames is not seen. For the rest of a base
///     the game's thirty short runs stay: in a comparison of four ways every frame brought 1 s and cost 9 frames a
///     second, and what he looks at first was complete after 35 s instead of 15.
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

    /// <summary>Never less: a player who runs off at once must find his floor.</summary>
    internal const double LeastMs = 4d;

    internal const double LeastUsualMs = 2d;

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
    /// <param name="hurry">Is something missing beside a player who sees it, or is nearly nothing there yet?</param>
    /// <param name="objects">So many are there or still to come.</param>
    internal void Look(double frameMs, bool hurry, int objects)
    {
        bool huge = objects > Huge;
        double good = huge ? GoodMs : GoodUsualMs;
        double late = huge ? LateMs : LateUsualMs;
        EveryFrame = hurry && On;
        if (!EveryFrame)
        {
            Ms = StartMs;
        }
        else if (frameMs <= good)
        {
            Ms = Math.Min(MostMs, Ms + Grow);
        }
        else if (frameMs > late)
        {
            Ms = Math.Max(huge ? LeastMs : LeastUsualMs, Ms * Shrink);
        }
        else
        {
            // just right
        }

        if (RuleLog.Due("CatchUpPace.Look", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CatchUpPace.Look", RuleLog.StatusSeconds, $"CatchUpPace.Look: frame {frameMs:0.0} ms, " +
                                                                     $"hurry={hurry}, objects={objects} -> every " +
                                                                     $"frame={EveryFrame}, {Ms:0.0} ms");
        }
    }
}
