// GroundHelpers.cs - Other cores help the game's one thread to build the ground (STR-08).

using System;
using System.Collections.Generic;
using System.Threading;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Other cores help the game's one thread to build the ground (STR-08). They use the game's own calculation, so the
///     ground is the same. The game's thread works on the first piece of the queue; the helpers take the ones behind
///     it. While a piece is in work it stands in a list of its own, so nobody orders it twice.
/// </summary>
internal static class GroundHelpers
{
    private const int Second = 1;
    private const int Kept = 64;
    private const int IdleMs = 10;

    private static readonly AccessTools.FieldRef<HeightmapBuilder, object> Lock =
        AccessTools.FieldRefAccess<HeightmapBuilder, object>("m_lock");

    private static readonly AccessTools.FieldRef<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>> Waiting =
        AccessTools.FieldRefAccess<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>>("m_toBuild");

    private static readonly AccessTools.FieldRef<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>> Ready =
        AccessTools.FieldRefAccess<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>>("m_ready");

    private static readonly Action<HeightmapBuilder, HeightmapBuilder.HMBuildData> Build =
        AccessTools.MethodDelegate<Action<HeightmapBuilder, HeightmapBuilder.HMBuildData>>(
            AccessTools.Method(typeof(HeightmapBuilder), "Build"));

    private static readonly List<HeightmapBuilder.HMBuildData> InWork = new();
    private static volatile HeightmapBuilder _builder;
    private static volatile bool _works;
    private static int _round;

    /// <summary>Begins to help. Each start has a number, so threads of an earlier one end by themselves.</summary>
    internal static void Begin()
    {
        int count = HelperCount.Of(Environment.ProcessorCount);
        int round = Interlocked.Increment(ref _round);
        _works = count > 0;
        for (int i = 0; i < count; i++)
        {
            var helper = new Thread(() => Work(round));
            helper.Name = $"KyPAN ground {i}";
            helper.IsBackground = true;
            helper.Priority = ThreadPriority.BelowNormal;
            helper.Start();
        }

        ModLog.Verbose($"GroundHelpers.Begin: {count} helper(s) on {Environment.ProcessorCount} core(s)");
    }

    /// <summary>No new piece is begun; what is in work still gets finished.</summary>
    internal static void End()
    {
        _works = false;
        _builder = null;
        ModLog.Verbose($"GroundHelpers.End: {InWork.Count} piece(s) in work");
    }

    /// <summary>
    ///     On the main thread, when the game asks for ground. Expected outcome: true while a helper builds this piece.
    /// </summary>
    internal static bool IsInWork(HeightmapBuilder builder, HeightmapBuilder.HMBuildData wanted)
    {
        // a mod that changes how the land is made may not be ready for several threads
        bool alone = !OtherMods.Use(typeof(WorldGenerator), "GetBiomeHeight") &&
                     !OtherMods.Use(typeof(WorldGenerator), "GetBaseHeight");
        _builder = _works && alone ? builder : null;
        bool result;
        lock (Lock(builder))
        {
            result = InWork.Exists(tile => UrgentGround.IsSame(tile, wanted));
        }

        if (RuleLog.Due("GroundHelpers.IsInWork", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundHelpers.IsInWork", RuleLog.DetailSeconds, $"GroundHelpers.IsInWork: alone={alone}, " +
                                                                           $"returns {result}");
        }

        return result;
    }

    // a background thread: it ends with the game
    private static void Work(int round)
    {
        ThreadNotes.Verbose($"GroundHelpers.Work: begins, start {round}");
        while (_works && round == Volatile.Read(ref _round))
        {
            HeightmapBuilder builder = _builder;
            object door = builder == null ? null : Lock(builder);
            if (door == null || !TryHelp(builder, door))
            {
                Thread.Sleep(IdleMs);
            }
        }
    }

    private static bool TryHelp(HeightmapBuilder builder, object door)
    {
        HeightmapBuilder.HMBuildData tile = null;
        lock (door)
        {
            List<HeightmapBuilder.HMBuildData> waiting = Waiting(builder);
            if (waiting.Count > Second)
            {
                tile = waiting[Second];
                waiting.RemoveAt(Second);
                InWork.Add(tile);
            }
        }

        if (tile != null)
        {
            Finish(builder, door, tile, TryBuild(builder, tile));
        }

        if (RuleLog.Take("GroundHelpers.TryHelp", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"GroundHelpers.TryHelp: built one={tile != null}");
        }

        return tile != null;
    }

    private static bool TryBuild(HeightmapBuilder builder, HeightmapBuilder.HMBuildData tile)
    {
        bool built = false;
        try
        {
            Build(builder, tile);
            built = tile.m_baseHeights != null;
        }
        catch (Exception ex)
        {
            _works = false;
            ThreadNotes.Warn($"GroundHelpers.TryBuild: at {tile.m_center} - {ex.GetType().FullName}: {ex.Message}. " +
                             $"The game's own thread builds the ground alone from now on.");
        }

        if (RuleLog.Take("GroundHelpers.TryBuild", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"GroundHelpers.TryBuild: at {tile.m_center}, returns {built}");
        }

        return built;
    }

    // what went wrong goes back into the queue for the game's own thread
    private static void Finish(HeightmapBuilder builder, object door, HeightmapBuilder.HMBuildData tile, bool built)
    {
        int ready;
        lock (door)
        {
            InWork.Remove(tile);
            (built ? Ready(builder) : Waiting(builder)).Add(tile);
            ready = Ready(builder).Count;
            if (ready > Kept)
            {
                Ready(builder).RemoveAt(0);
            }
        }

        if (RuleLog.Take("GroundHelpers.Finish", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"GroundHelpers.Finish: at {tile.m_center}, built={built}, {ready} ready");
        }
    }
}
