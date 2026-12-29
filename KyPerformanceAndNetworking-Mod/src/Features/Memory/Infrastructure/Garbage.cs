// Garbage.cs - Garbage of the program is collected rarely and when nobody notices it, within limits (SAV-12).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Domain;
using UnityEngine;
using UnityEngine.Scripting;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>Garbage of the program is collected rarely and when nobody notices it, within limits (SAV-12).</summary>
internal static class Garbage
{
    /// <summary>So long a part takes.</summary>
    internal const int PartMilliseconds = 1;

    private const ulong NanosecondsPerMillisecond = 1_000_000;
    private const long LeastMegabytes = 128;
    private const long MostMegabytes = 1024;

    // in play a smaller share of the free memory, and no more waiting when little is left; not more than that: with
    // 3072 MB there were fewer stops, but some after a collection took 280 to 790 ms instead of 50 to 270 (2026-12-27)
    internal const long PlayMegabytes = 768;
    private const long PlayShare = 8;
    private const long ShortMegabytes = 1024;
    private const float AskSeconds = 10f;

    private static readonly AccessTools.FieldRef<MusicMan, float> FightTime =
        AccessTools.FieldRefAccess<MusicMan, float>("m_combatTimer");

    // only a test changes these two, to compare them in one game (C01)
    private static long _playMegabytes = PlayMegabytes;
    private static int _partMilliseconds = PartMilliseconds;
    private static bool _more;
    private static int _finished;
    private static bool _ready;
    private static bool _short;
    private static float _askAt;
    private static GarbageTiming _timing;

    internal static void Enter()
    {
        // a dedicated server has no screen and no fight of its own
        long free = FreeMemory.Megabytes();
        long limit = Math.Min(MostMegabytes, (free < 0 ? SystemInfo.systemMemorySize / 4 : free) / 4);
        bool holds = !ZNet.instance.IsDedicated() && limit >= LeastMegabytes;
        long play = Math.Min(_playMegabytes, Math.Max(0L, free) / PlayShare);
        bool playToo = GarbageCollector.isIncremental && play >= LeastMegabytes;
        long inPlay = playToo ? play << 20 : 0L;
        _timing = holds ? new GarbageTiming(limit << Units.MegabyteBits, inPlay) : null;
        ModLog.Verbose($"Garbage.Enter: holds={holds}, {limit} MB while loading, {play} MB in play={playToo}, {free} " +
                       $"MB are free");
    }

    /// <summary>For a test: other values from now on, until the game is closed or others are given.</summary>
    /// <param name="playMegabytes">So much more memory in normal play; 0 leaves that to the game.</param>
    /// <param name="partMilliseconds">So long one part takes.</param>
    internal static void Tune(long playMegabytes, int partMilliseconds)
    {
        _playMegabytes = Math.Max(0L, playMegabytes);
        _partMilliseconds = Math.Max(1, partMilliseconds);
        ModLog.Info($"Garbage.Tune: {_playMegabytes} MB in play, parts of {_partMilliseconds} ms");
        if (_timing != null)
        {
            Forget();
            Enter();
        }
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
            if (now >= _askAt)
            {
                _askAt = now + AskSeconds;
                long free = FreeMemory.Megabytes();
                _short = free is >= 0L and < ShortMegabytes;
            }

            GarbageStep step = _timing.Next(loading, _ready, fight, GC.GetTotalMemory(false), _more, now,
                _short || Menu.IsVisible());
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
        _finished = 0;
        _short = false;
        _askAt = 0f;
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
            ModLog.Verbose($"Garbage.Do: collected all, {GC.GetTotalMemory(false) >> Units.MegabyteBits} MB are left");
        }

        // it mostly ends while another method asks for memory, so it counts from the moment the parts began
        _finished = step == GarbageStep.Part ? _finished : GC.CollectionCount(0);
        bool part = GarbageTiming.HasMore(step == GarbageStep.Part, _finished, GC.CollectionCount(0));
        bool more = part && GarbageCollector.CollectIncremental((ulong)_partMilliseconds * NanosecondsPerMillisecond);
        _more = GarbageTiming.HasMore(more, _finished, GC.CollectionCount(0));
        MemoryFeature.Collecting.Counter.Count(step == GarbageStep.Hold);
        if (RuleLog.Due("Garbage.Do", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Garbage.Do", RuleLog.DetailSeconds, $"Garbage.Do: {step}, more={_more}");
        }
    }
}
