// UrgentGround.cs - Ground the game needs right now is built at once instead of waiting in the queue (STR-08).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Ground the game needs right now is built at once instead of waiting in the queue (STR-08). In the game the main
///     thread stands still until the one builder thread has finished everything that was asked for earlier. The
///     builder's own calculation is used, so the ground is the same.
/// </summary>
internal static class UrgentGround
{
    private const int InWork = 0;

    private static readonly AccessTools.FieldRef<HeightmapBuilder, object> Lock =
        AccessTools.FieldRefAccess<HeightmapBuilder, object>("m_lock");

    private static readonly AccessTools.FieldRef<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>> Waiting =
        AccessTools.FieldRefAccess<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>>("m_toBuild");

    private static readonly AccessTools.FieldRef<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>> Ready =
        AccessTools.FieldRefAccess<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>>("m_ready");

    private static readonly Action<HeightmapBuilder, HeightmapBuilder.HMBuildData> Build =
        AccessTools.MethodDelegate<Action<HeightmapBuilder, HeightmapBuilder.HMBuildData>>(
            AccessTools.Method(typeof(HeightmapBuilder), "Build"));

    /// <summary>
    ///     Expected outcome: the ground when it was built here; null when it is ready already or being built right now,
    ///     then the game fetches it.
    /// </summary>
    internal static HeightmapBuilder.HMBuildData TryBuild(HeightmapBuilder builder, HeightmapBuilder.HMBuildData wanted)
    {
        bool mine;
        bool inWork = GroundHelpers.IsInWork(builder, wanted);
        lock (Lock(builder))
        {
            bool done = Ready(builder).Exists(tile => IsSame(tile, wanted));
            mine = !inWork && !done && TakeFromQueue(Waiting(builder), wanted);
        }

        if (mine)
        {
            Build(builder, wanted);
        }

        LoadingFeature.Ground.Counter.Count(mine);
        ModLog.Verbose($"UrgentGround.TryBuild: at {wanted.m_center}, built here={mine}");
        return mine ? wanted : null;
    }

    /// <summary>
    ///     Expected outcome: the finished ground, which stays where it is; null when it is not ready.
    /// </summary>
    internal static HeightmapBuilder.HMBuildData Look(HeightmapBuilder builder, HeightmapBuilder.HMBuildData wanted)
    {
        HeightmapBuilder.HMBuildData found;
        lock (Lock(builder))
        {
            found = Ready(builder).Find(tile => IsSame(tile, wanted));
        }

        ModLog.Verbose($"UrgentGround.Look: at {wanted.m_center}, found={found != null}");
        return found;
    }

    /// <summary>Do both mean the same piece of ground?</summary>
    internal static bool IsSame(HeightmapBuilder.HMBuildData tile, HeightmapBuilder.HMBuildData wanted)
    {
        bool result = tile.IsEqual(wanted.m_center, wanted.m_width, wanted.m_scale, wanted.m_distantLod,
            wanted.m_worldGen);
        return RuleLog.Decision("UrgentGround.IsSame", result);
    }

    // the builder thread works on the first one of the queue and removes it when it is done
    private static bool TakeFromQueue(List<HeightmapBuilder.HMBuildData> waiting, HeightmapBuilder.HMBuildData wanted)
    {
        int place = waiting.FindIndex(tile => IsSame(tile, wanted));
        if (place > InWork)
        {
            waiting.RemoveAt(place);
        }

        if (RuleLog.Due("UrgentGround.TakeFromQueue", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UrgentGround.TakeFromQueue", RuleLog.DetailSeconds,
                $"UrgentGround.TakeFromQueue: place {place}, {waiting.Count} waiting");
        }

        return place != InWork;
    }
}
