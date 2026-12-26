// ThreadWork.cs - In how much of the time did the main thread work? (FND-09)

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     In how much of the time did the main thread work (FND-09)? A thread that waits for the picture sleeps, and
///     Windows counts only the time it was awake, in steps of 16 ms. Other systems do not tell.
/// </summary>
internal static class ThreadWork
{
    private const double TicksPerMs = 10000d;
    private const double Unknown = -1d;
    private static readonly Stopwatch Clock = new();
    private static bool _asks = true;
    private static double _before;

    /// <summary>Expected outcome: the share since the last call, 0 to about 1; below 0 when nobody knows.</summary>
    internal static double Share()
    {
        double share = Unknown;
        try
        {
            if (_asks && GetThreadTimes(GetCurrentThread(), out _, out _, out long inside, out long own))
            {
                double worked = (inside + own) / TicksPerMs;
                double passed = Clock.Elapsed.TotalMilliseconds;
                share = passed > 0d ? (worked - _before) / passed : Unknown;
                _before = worked;
                Clock.Restart();
            }
        }
        catch (Exception ex)
        {
            _asks = false;
            ModLog.Verbose($"ThreadWork: is not asked again - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.Due("ThreadWork.Share", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ThreadWork.Share", RuleLog.DetailSeconds, $"ThreadWork.Share: asks={_asks}, returns " +
                                                                     $"{share:0.00}");
        }

        return share;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetThreadTimes(IntPtr thread, out long made, out long ended, out long inside,
        out long own);
}
