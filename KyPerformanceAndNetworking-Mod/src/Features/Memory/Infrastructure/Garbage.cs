// Garbage.cs - Garbage of the program is not collected while loading or in a fight, within limits (SAV-12).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Domain;
using UnityEngine;
using UnityEngine.Scripting;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>Garbage of the program is not collected while loading or in a fight, within limits (SAV-12).</summary>
internal static class Garbage
{
    // a part takes one millisecond
    private const ulong PartNanoseconds = 1_000_000;
    private const long LeastMegabytes = 128;
    private const long MostMegabytes = 1024;

    private static readonly AccessTools.FieldRef<MusicMan, float> FightTime =
        AccessTools.FieldRefAccess<MusicMan, float>("m_combatTimer");

    private static bool _more;
    private static bool _ready;
    private static GarbageTiming _timing;

    internal static void Enter()
    {
        // a dedicated server has no screen and no fight of its own
        long free = FreeMemory.Megabytes();
        long limit = Math.Min(MostMegabytes, (free < 0 ? SystemInfo.systemMemorySize / 4 : free) / 4);
        bool holds = !ZNet.instance.IsDedicated() && limit >= LeastMegabytes;
        _timing = holds ? new GarbageTiming(limit << 20) : null;
        ModLog.Verbose($"Garbage.Enter: holds={holds}, {limit} MB while loading, in " +
                       $"parts={GarbageCollector.isIncremental}");
    }

    /// <summary>The loading screen is about to go away.</summary>
    internal static void ScreenEnds()
    {
        _ready = true;

        if (RuleLog.Due("Garbage.ScreenEnds", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Garbage.ScreenEnds", RuleLog.DetailSeconds, $"Garbage.ScreenEnds: ready={_ready}");
        }
    }

    internal static void Round(float now)
    {
        if (_timing != null)
        {
            bool loading = SpareTime.Loading;
            bool fight = GarbageCollector.isIncremental && MusicMan.instance != null &&
                         FightTime(MusicMan.instance) > 0f;
            GarbageStep step = _timing.Next(loading, _ready, fight, GC.GetTotalMemory(false), _more, now);
            Do(step);
            _ready &= loading;
        }

        if (RuleLog.Due("Garbage.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Garbage.Round", RuleLog.DetailSeconds, $"Garbage.Round: at {now:0}s, mode " +
                                                                  $"{GarbageCollector.GCMode}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"Garbage.Forget: mode was {GarbageCollector.GCMode}");
        GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;
        _timing = null;
        _ready = false;
        _more = false;
    }

    private static void Do(GarbageStep step)
    {
        GarbageCollector.Mode mode =
            step == GarbageStep.Usual ? GarbageCollector.Mode.Enabled : GarbageCollector.Mode.Manual;
        if (GarbageCollector.GCMode != mode)
        {
            GarbageCollector.GCMode = mode;
        }

        if (step == GarbageStep.Full)
        {
            GC.Collect();
            ModLog.Verbose($"Garbage.Do: collected all, {GC.GetTotalMemory(false) >> 20} MB are left");
        }

        _more = step == GarbageStep.Part && GarbageCollector.CollectIncremental(PartNanoseconds);
        MemoryFeature.Collecting.Counter.Count(step == GarbageStep.Hold);
        if (RuleLog.Due("Garbage.Do", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Garbage.Do", RuleLog.DetailSeconds, $"Garbage.Do: {step}, more={_more}");
        }
    }
}
