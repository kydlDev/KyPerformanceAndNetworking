// StartGarbage.cs - Memory is not cleaned up while the mods start, but once the menu is there (SAV-16).

using System;
using System.Threading;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Memory.Domain;
using UnityEngine;
using UnityEngine.Scripting;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>
///     Memory is not cleaned up while the mods start, but once the menu is there (SAV-16). All mods start within one
///     frame, so nobody could look at the memory in between: a thread of its own does, and cleans up when too much is
///     used.
/// </summary>
internal static class StartGarbage
{
    private const int LookMilliseconds = 20;

    private static volatile bool _holds;
    private static StartHold _hold;
    private static long _limit;
    private static int _before;

    internal static bool IsHolding => _holds;

    internal static void Begin(double now)
    {
        long free = FreeMemory.Megabytes();
        _limit = StartHold.Limit(free, SystemInfo.systemMemorySize) << Units.MegabyteBits;
        _before = GC.CollectionCount(0);
        _hold = new StartHold(now);
        _holds = _limit > 0L;
        if (_holds)
        {
            GarbageCollector.GCMode = GarbageCollector.Mode.Manual;
            var watch = new Thread(Watch) { Name = "KyPAN start", IsBackground = true };
            watch.Start();
        }

        ModLog.Verbose($"StartGarbage.Begin: holds={_holds}, {free} MB free, up to {_limit >> Units.MegabyteBits} " +
                       $"MB, {_before} cleanup(s) before");
    }

    /// <summary>In every frame. Expected outcome: true when it is over, and then memory is as in the game.</summary>
    internal static bool IsOver(bool menu, bool world, double now)
    {
        bool over = !_holds || _hold.IsOver(menu, world, now);
        if (over)
        {
            End(menu ? "the menu is there" : "a world starts");
        }

        return RuleLog.Decision("StartGarbage.IsOver", over);
    }

    internal static void End(string why)
    {
        if (_holds)
        {
            _holds = false;
            GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;
            ModLog.Info($"Early start: {GC.CollectionCount(0) - _before} memory cleanup(s) while the mods started, " +
                        $"{GC.GetTotalMemory(false) >> Units.MegabyteBits} MB in use now ({why})");
        }

        ModLog.Verbose($"StartGarbage.End: holds={_holds}, {why}");
    }

    // on its own thread
    private static void Watch()
    {
        try
        {
            long least = GC.GetTotalMemory(false);
            while (_holds)
            {
                long used = GC.GetTotalMemory(false);
                least = Math.Min(least, used);
                if (used - least > _limit)
                {
                    GC.Collect();
                    least = GC.GetTotalMemory(false);
                }

                Thread.Sleep(LookMilliseconds);
            }

            ThreadNotes.Verbose($"StartGarbage.Watch: ends, at least {least >> Units.MegabyteBits} MB were in use");
        }
        catch (Exception ex)
        {
            ThreadNotes.Warn($"StartGarbage.Watch: {ex.GetType().FullName}: {ex.Message}. Nobody looks at the memory " +
                             $"until the menu is there.");
        }
    }
}
