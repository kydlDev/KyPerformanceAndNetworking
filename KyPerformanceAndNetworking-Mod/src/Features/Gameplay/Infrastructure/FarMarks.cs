// FarMarks.cs - Corrects objects of the saved world that are wrongly marked as visible from afar (FIX-30). Changes the
// saved world, off by default.

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Corrects objects of the saved world that are wrongly marked as visible from afar (FIX-30), on the server or
///     host. First it only counts, a few areas per frame, and says what it found; then it corrects them bit by bit. The
///     game does the same with every object that a player comes near. The game is asked for a backup of the world
///     before the first change is saved.
/// </summary>
internal static class FarMarks
{
    private const double FrameMs = 1d;
    private const int Named = 8;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Areas =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly Dictionary<int, bool?> Kinds = new();
    private static readonly Queue<ZDO> Wrong = new();
    private static readonly Stopwatch Clock = new();
    private static bool _counting;
    private static int _area;
    private static int _looked;
    private static int _corrected;

    /// <summary>Once in every world, and when it is switched on in the middle of one.</summary>
    internal static void Begin()
    {
        Forget();
        _counting = ZNet.instance.IsServer();
        ModLog.Verbose($"FarMarks.Begin: counts={_counting}");
    }

    internal static void Round(float now)
    {
        if (_counting || Wrong.Count > 0)
        {
            double budget = SpareTime.Grant(WorkPriority.Low, FrameMs, false);
            Clock.Restart();
            while ((_counting || Wrong.Count > 0) && Clock.Elapsed.TotalMilliseconds < budget)
            {
                Step();
            }

            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        }

        if (RuleLog.Due("FarMarks.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarMarks.Round", RuleLog.DetailSeconds, $"FarMarks.Round: at {now:0}s, area {_area}, " +
                                                                   $"{Wrong.Count} to correct, {_corrected} done");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FarMarks.Forget: {_corrected} corrected, {Wrong.Count} not");
        Wrong.Clear();
        Kinds.Clear();
        _counting = false;
        _area = 0;
        _looked = 0;
        _corrected = 0;
    }

    private static void Step()
    {
        if (_counting)
        {
            CountArea();
        }
        else
        {
            CorrectNext();
        }

        if (RuleLog.Due("FarMarks.Step", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarMarks.Step", RuleLog.DetailSeconds, $"FarMarks.Step: counting={_counting}");
        }
    }

    private static void CountArea()
    {
        List<ZDO>[] areas = Areas(ZDOMan.instance);
        List<ZDO> records = areas[_area];
        if (records != null)
        {
            _looked += records.Count;
            records.Where(IsWrong).ToList().ForEach(Wrong.Enqueue);
        }

        _area++;
        _counting = _area < areas.Length;
        if (!_counting)
        {
            Tell();
        }

        if (RuleLog.Due("FarMarks.CountArea", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarMarks.CountArea", RuleLog.DetailSeconds, $"FarMarks.CountArea: {_area} of " +
                                                                       $"{areas.Length}, {_looked} object(s), " +
                                                                       $"{Wrong.Count} wrong");
        }
    }

    // everything is counted, nothing is changed yet
    private static void Tell()
    {
        if (Wrong.Count > 0)
        {
            string kinds = string.Join(", ", Wrong.GroupBy(record => record.GetPrefab())
                .OrderByDescending(kind => kind.Count()).Take(Named)
                .Select(kind => $"{ZNetScene.instance.GetPrefab(kind.Key).name} {kind.Count()}"));
            ZNet.World.m_createBackupBeforeSaving = true;
            ModLog.Warn($"{Wrong.Count} of {_looked} objects in this world are wrongly marked as visible from afar " +
                        $"(most: {kinds}). They are corrected now, and the next save writes that into the world. " +
                        $"This cannot be undone by switching the setting off. The game was asked for a backup before " +
                        $"that save.");
        }
        else
        {
            ModLog.Info($"None of {_looked} objects in this world is wrongly marked as visible from afar. Nothing " +
                        $"was changed.");
        }
    }

    private static void CorrectNext()
    {
        ZDO record = Wrong.Dequeue();

        // it may be gone, or somebody came near it since it was counted
        bool wrong = record.IsValid() && IsWrong(record);
        if (wrong)
        {
            record.SetDistant(false);
            _corrected++;
        }

        GameplayFeature.Marks.Counter.Count(wrong);
        if (Wrong.Count == 0)
        {
            ModLog.Info($"{_corrected} objects are no longer marked as visible from afar.");
        }

        if (RuleLog.Due("FarMarks.CorrectNext", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarMarks.CorrectNext", RuleLog.DetailSeconds, $"FarMarks.CorrectNext: wrong={wrong}, " +
                                                                         $"{Wrong.Count} left");
        }
    }

    private static bool IsWrong(ZDO record)
    {
        bool result = FarMarkRules.IsWrong(record.Distant, KindHasMark(record.GetPrefab()),
            record.HasOwner() && !record.IsOwner());
        return RuleLog.Decision("FarMarks.IsWrong", result);
    }

    private static bool? KindHasMark(int kind)
    {
        if (!Kinds.TryGetValue(kind, out bool? mark))
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(kind);
            ZNetView view = prefab == null ? null : prefab.GetComponent<ZNetView>();
            mark = view == null ? null : view.m_distant;
            Kinds[kind] = mark;
        }

        if (RuleLog.Due("FarMarks.KindHasMark", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarMarks.KindHasMark", RuleLog.DetailSeconds, $"FarMarks.KindHasMark: {kind}, returns " +
                                                                         $"{mark}");
        }

        return mark;
    }
}
