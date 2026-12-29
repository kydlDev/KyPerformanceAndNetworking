// ObjectRemoval.cs - Takes objects that are out of reach out of the scene, a limited number per run (STR-03).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Takes objects that are out of reach out of the scene, a limited number per run (STR-03). The game removes all of
///     them in one frame. The look for them is shared out too: one over all objects of a large base takes 50 ms. What
///     came back into reach meanwhile is left alone.
/// </summary>
internal static class ObjectRemoval
{
    private const int LowestByte = 0xFF;

    // between two looks at a place where he stays
    private const double RestSeconds = 2d;

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    // what goes, in this order, and how far it is done
    private static readonly List<ZNetView> OutOfReach = new();

    // the look that goes on now: all objects of the moment when it began
    private static readonly List<ZNetView> Moving = new();
    private static readonly List<ZNetView> Loose = new();
    private static readonly List<ZNetView> Later = new();
    private static readonly Dictionary<int, bool> HasBody = new();
    private static readonly Stopwatch Clock = new();
    private static ZNetView[] _all = Array.Empty<ZNetView>();
    private static int _count;
    private static int _looked;
    private static int _next;
    private static int _movingLeft;
    private static int _outBefore;
    private static Vector2s _beganIn;
    private static bool _byPlace;
    private static byte _mark;
    private static double _restUntil;

    /// <summary>How many objects must still go after the last run.</summary>
    internal static int Left { get; private set; }

    /// <summary>The game's lists tell what is in reach.</summary>
    internal static void Run(ZNetScene scene, List<ZDO> near, List<ZDO> far)
    {
        _byPlace = false;
        _mark = Mark(near, far);
        _restUntil = 0d;
        Work(Instances(scene));
        if (RuleLog.Due("ObjectRemoval.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.Run", RuleLog.DetailSeconds, $"ObjectRemoval.Run: {near.Count} near, " +
                                                                      $"{far.Count} far");
        }
    }

    /// <summary>The zone of a record tells whether it is in reach, so nothing has to be marked (STR-01).</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="fresh">The player is in another zone: a new look begins at once.</param>
    internal static void RunByPlace(ZNetScene scene, bool fresh)
    {
        _byPlace = true;
        if (fresh)
        {
            Moving.Clear();
            Loose.Clear();
            Later.Clear();
            _looked = _count;
            _restUntil = 0d;
        }

        Work(Instances(scene));
        if (RuleLog.Due("ObjectRemoval.RunByPlace", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.RunByPlace", RuleLog.DetailSeconds, $"ObjectRemoval.RunByPlace: new " +
                                                                             $"place={fresh}, {Left} left");
        }
    }

    /// <summary>This one is out of reach: it need not wait for the next look.</summary>
    internal static void Add(ZNetView view)
    {
        OutOfReach.Add(view);
        if (RuleLog.Due("ObjectRemoval.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.Add", RuleLog.DetailSeconds, $"ObjectRemoval.Add: {view.name}");
        }
    }

    // while a look goes on nobody knows yet, and when he went on meanwhile its first part is old: one more run
    private static int CountLeft()
    {
        bool open = _looked < _count || !Zone().Equals(_beganIn);
        return RuleLog.Decision("ObjectRemoval.CountLeft", OutOfReach.Count - _next + (open ? 1 : 0));
    }

    private static bool IsOut(ZNetView view)
    {
        return RuleLog.Decision("ObjectRemoval.IsOut",
            view != null && view.GetZDO() is { } record && IsOut(record));
    }

    private static bool IsOut(ZDO record)
    {
        return RuleLog.Decision("ObjectRemoval.IsOut",
            _byPlace ? !SceneBook.Reaches(record) : record.TempRemoveEarmark != _mark);
    }

    private static void Work(Dictionary<ZDO, ZNetView> instances)
    {
        bool loading = SpareTime.Loading;
        Look(instances, loading);
        double wanted = loading ? WorkLimit.LoadingMs : WorkLimit.PlayMs;
        double budget = _next < OutOfReach.Count ? SpareTime.Grant(WorkPriority.Low, wanted, false) : 0d;
        Clock.Restart();
        int removed = 0;
        int parts = 0;

        // what moves by itself goes at once: a creature must not stand still at the edge of the view
        while (_next < OutOfReach.Count &&
               (_movingLeft > 0 || WorkLimit.MayRemove(removed, parts, Clock.Elapsed.TotalMilliseconds, budget,
                   loading)))
        {
            ZNetView view = OutOfReach[_next++];
            _movingLeft--;
            if (IsOut(view))
            {
                parts += view.transform.hierarchyCount;
                Remove(instances, view);
                removed++;
            }
        }

        if (removed > 0)
        {
            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
            LoadingFeature.Removal.Counter.Count(_next >= OutOfReach.Count);
        }

        Left = CountLeft();
        if (RuleLog.Due("ObjectRemoval.Work", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ObjectRemoval.Work", RuleLog.StatusSeconds,
                $"ObjectRemoval.Work: removed={removed}, {Left} left, {parts} part(s), loading={loading}, " +
                $"took={Clock.Elapsed.TotalMilliseconds:0.00}ms");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ObjectRemoval.Forget: {OutOfReach.Count} object(s)");
        OutOfReach.Clear();
        Moving.Clear();
        Loose.Clear();
        Later.Clear();
        HasBody.Clear();
        _all = Array.Empty<ZNetView>();
        _count = 0;
        _looked = 0;
        _next = 0;
        _movingLeft = 0;
        _outBefore = 0;
        _restUntil = 0d;
        Left = 0;
    }

    // the game's own way: everything in reach gets this frame's mark, what has another mark is out of reach
    private static byte Mark(List<ZDO> near, List<ZDO> far)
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

        return RuleLog.Decision("ObjectRemoval.Mark", mark);
    }

    // a look over all objects takes as many runs as it needs; then the next one begins
    private static void Look(Dictionary<ZDO, ZNetView> instances, bool loading)
    {
        bool goesOn = _looked < _count;
        if (loading || (!goesOn && Time.unscaledTimeAsDouble >= _restUntil))
        {
            Begin(instances);
            goesOn = true;
        }

        int until = WorkLimit.LookUntil(_looked, _count, loading);
        bool keep = LifecycleRules.IsAttached(LoadingFeature.Borders.State) && KeepRules.MayKeep(_outBefore);
        for (; _looked < until; _looked++)
        {
            keep = Weigh(_all[_looked], loading, keep);
        }

        if (goesOn && _looked >= _count)
        {
            Finish();
        }

        if (RuleLog.Due("ObjectRemoval.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.Look", RuleLog.DetailSeconds, $"ObjectRemoval.Look: {_looked} of {_count}, " +
                                                                       $"{OutOfReach.Count} out of reach, keep={keep}");
        }
    }

    // returns whether more may be kept
    private static bool Weigh(ZNetView view, bool loading, bool keep)
    {
        bool result = keep;
        ZDO record = view.GetZDO();
        if (record != null && IsOut(record))
        {
            result = keep && KeepRules.MayKeep(BorderKeep.Kept);
            if (!result || !BorderKeep.Keeps(view, loading))
            {
                Sort(view, record);
            }
        }

        return RuleLog.Decision("ObjectRemoval.Weigh", result);
    }

    private static void Finish()
    {
        _restUntil = _byPlace ? Time.unscaledTimeAsDouble + RestSeconds : 0d;

        // what the last look left over is found again by this one
        OutOfReach.Clear();
        OutOfReach.AddRange(Moving);
        OutOfReach.AddRange(Loose);
        OutOfReach.AddRange(Later);
        _next = 0;
        _movingLeft = Moving.Count;
        _outBefore = OutOfReach.Count + BorderKeep.Kept;
        Moving.Clear();
        Loose.Clear();
        Later.Clear();
        ModLog.Verbose($"ObjectRemoval.Finish: {_outBefore} out of reach, {_movingLeft} of them move");
    }

    private static void Begin(Dictionary<ZDO, ZNetView> instances)
    {
        _count = instances.Count;
        _looked = 0;
        _beganIn = Zone();
        if (_all.Length < _count)
        {
            _all = new ZNetView[_count + _count / Units.Quarter];
        }

        instances.Values.CopyTo(_all, 0);
        Array.Clear(_all, _count, _all.Length - _count);
        BorderKeep.NextRun();
        if (RuleLog.Due("ObjectRemoval.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.Begin", RuleLog.DetailSeconds, $"ObjectRemoval.Begin: {_count} object(s)");
        }
    }

    private static Vector2s Zone()
    {
        return RuleLog.Decision("ObjectRemoval.Zone", ZoneSystem.GetZone(ZNet.instance.GetReferencePosition()));
    }

    // creatures and items first, then what is loose, then what it stands on
    private static void Sort(ZNetView view, ZDO record)
    {
        bool canWait = record.Persistent && record.Type != ZDO.ObjectType.Default;
        List<ZNetView> rest = canWait ? Later : Loose;
        (Moves(record.GetPrefab(), view) ? Moving : rest).Add(view);
        if (RuleLog.Due("ObjectRemoval.Sort", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemoval.Sort", RuleLog.DetailSeconds, $"ObjectRemoval.Sort: {view.name}, can " +
                                                                       $"wait={canWait}");
        }
    }

    // asking an object for its body is slow, and a wall never has one
    private static bool Moves(int prefab, ZNetView view)
    {
        if (!HasBody.TryGetValue(prefab, out bool has))
        {
            HasBody[prefab] = has = view.GetComponent<Rigidbody>() != null;
        }

        return RuleLog.Decision("ObjectRemoval.Moves",
            has && view.TryGetComponent(out Rigidbody body) && !body.isKinematic);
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
