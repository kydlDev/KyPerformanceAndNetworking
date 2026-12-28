// StartHold.cs - How long and with how much memory do cleanups wait while the mods start (SAV-16)?

using System;

namespace KyPerformanceAndNetworking.Features.Memory.Domain;

/// <summary>
///     How long and with how much memory do cleanups wait while the mods start (SAV-16)? With many mods the game
///     stopped 448 times for them before the menu was there, and nearly everything it looked through was still in use.
/// </summary>
internal sealed class StartHold
{
    /// <summary>The menu is shown for so many frames: everything that comes with it is done.</summary>
    internal const int MenuFrames = 10;

    /// <summary>It never waits longer, whatever happens.</summary>
    internal const double MostSeconds = 300d;

    private const long MostMegabytes = 2048;
    private const long LeastMegabytes = 256;

    // so much of the free memory at most, or of all of it when nobody knows what is free
    private const long Share = 4;

    private readonly double _began;
    private int _shown;

    /// <param name="now">Seconds.</param>
    internal StartHold(double now)
    {
        _began = now;
        RuleLog.Verbose($"StartHold: began at {now:0.0}s");
    }

    /// <summary>
    ///     Megabytes of new garbage before it is cleaned up all the same. Expected outcome: 0 when this PC has too
    ///     little memory to wait at all.
    /// </summary>
    /// <param name="free">Free megabytes, or a negative number when nobody knows.</param>
    /// <param name="all">All megabytes of the PC.</param>
    internal static long Limit(long free, long all)
    {
        long limit = Math.Min(MostMegabytes, (free < 0L ? all / Share : free) / Share);
        return RuleLog.Decision("StartHold.Limit", limit < LeastMegabytes ? 0L : limit);
    }

    /// <param name="menu">Is the main menu shown in this frame?</param>
    /// <param name="world">Does a world start already, as on a dedicated server?</param>
    /// <param name="now">Seconds.</param>
    internal bool IsOver(bool menu, bool world, double now)
    {
        _shown = menu ? _shown + 1 : 0;
        return RuleLog.Decision("StartHold.IsOver", world || _shown >= MenuFrames || now - _began > MostSeconds);
    }
}
