// ObjectRemoval.cs - Takes objects that are out of reach out of the scene, a limited number per run (STR-03).

using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Takes objects that are out of reach out of the scene, a limited number per run (STR-03). The game removes all of
///     them in one frame. What is left over is found again in the next run, 30 times a second, and an object that came
///     back into reach is then simply no longer among them.
/// </summary>
internal static class ObjectRemoval
{
    private const int LowestByte = 0xFF;

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly List<ZNetView> OutOfReach = new();
    private static readonly List<ZNetView> Later = new();
    private static readonly List<ZNetView> Moving = new();
    private static readonly Stopwatch Clock = new();

    /// <summary>How many objects must still go after the last run.</summary>
    internal static int Left { get; private set; }

    internal static void Run(ZNetScene scene, List<ZDO> near, List<ZDO> far)
    {
        Dictionary<ZDO, ZNetView> instances = Instances(scene);
        bool loading = SpareTime.Loading;
        FindOutOfReach(instances, near, far, loading);
        double wanted = loading ? WorkLimit.LoadingMs : WorkLimit.PlayMs;
        double budget = OutOfReach.Count > 0 ? SpareTime.Grant(WorkPriority.Low, wanted, false) : 0d;
        Clock.Restart();
        int removed = 0;
        int parts = 0;

        // what moves by itself goes at once: a creature must not stand still at the edge of the view
        while (removed < OutOfReach.Count &&
               (removed < Moving.Count || WorkLimit.MayRemove(removed, parts, Clock.Elapsed.TotalMilliseconds, budget,
                   loading)))
        {
            parts += OutOfReach[removed].transform.hierarchyCount;
            Remove(instances, OutOfReach[removed]);
            removed++;
        }

        if (OutOfReach.Count > 0)
        {
            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
            LoadingFeature.Removal.Counter.Count(removed == OutOfReach.Count);
        }

        if (RuleLog.Due("ObjectRemoval.Run", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ObjectRemoval.Run", RuleLog.StatusSeconds,
                $"ObjectRemoval.Run: removed={removed} of {OutOfReach.Count}, {parts} part(s), loading={loading}, " +
                $"took={Clock.Elapsed.TotalMilliseconds:0.00}ms");
        }

        Left = OutOfReach.Count - removed;
        OutOfReach.Clear();
        Moving.Clear();
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ObjectRemoval.Forget: {OutOfReach.Count} object(s)");
        OutOfReach.Clear();
        Moving.Clear();
        Later.Clear();
        Left = 0;
    }

    // the game's own way: everything in reach gets this frame's mark, what has another mark is out of reach
    private static void FindOutOfReach(Dictionary<ZDO, ZNetView> instances, List<ZDO> near, List<ZDO> far,
        bool loading)
    {
        byte mark = (byte)(Time.frameCount & LowestByte);
        foreach (ZDO record in near)
        {
            record.TempRemoveEarmark = mark;
        }

        foreach (ZDO record in far)
        {
            record.TempRemoveEarmark = mark;
        }

        OutOfReach.Clear();
        Moving.Clear();
        Later.Clear();
        BorderKeep.NextRun();
        bool keep = LifecycleRules.IsAttached(LoadingFeature.Borders.State);
        foreach (ZNetView view in instances.Values)
        {
            if (view.GetZDO().TempRemoveEarmark != mark && !(keep && BorderKeep.Keeps(view, loading)))
            {
                // creatures and items first, then what is loose, then what it stands on
                ZDO record = view.GetZDO();
                bool canWait = record.Persistent && record.Type != ZDO.ObjectType.Default;
                List<ZNetView> rest = canWait ? Later : OutOfReach;
                (Moves(view) ? Moving : rest).Add(view);
            }
        }

        OutOfReach.InsertRange(0, Moving);
        OutOfReach.AddRange(Later);

        if (RuleLog.Due("ObjectRemoval.FindOutOfReach", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.FindOutOfReach", RuleLog.DetailSeconds,
                $"ObjectRemoval.FindOutOfReach: {OutOfReach.Count} of {instances.Count}");
        }
    }

    private static bool Moves(ZNetView view)
    {
        return RuleLog.Decision("ObjectRemoval.Moves", view.TryGetComponent(out Rigidbody body) && !body.isKinematic);
    }

    private static void Remove(Dictionary<ZDO, ZNetView> instances, ZNetView view)
    {
        ZDO record = view.GetZDO();
        view.ResetZDO();
        Object.Destroy(view.gameObject);
        if (!record.Persistent && record.IsOwner())
        {
            ZDOMan.instance.DestroyZDO(record);
        }

        instances.Remove(record);
        if (RuleLog.Due("ObjectRemoval.Remove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.Remove", RuleLog.DetailSeconds,
                $"ObjectRemoval.Remove: {view.name}, saved={record.Persistent}");
        }
    }
}
