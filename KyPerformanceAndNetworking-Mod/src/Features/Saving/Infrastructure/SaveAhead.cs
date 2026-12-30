// SaveAhead.cs - The values for the next automatic world save are copied before it, a little per frame (SAV-02).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Saving.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     The values for the next automatic world save are copied before it, a little per frame (SAV-02). The save still
///     shows one single moment of the world: every object carries a number that rises with each change, and what
///     changed after it was copied is copied again in the moment of the save. Some of the prepared copies are compared
///     with the living objects each time; a single difference ends it for this world.
/// </summary>
internal static class SaveAhead
{
    private const int Samples = 200;
    private const int Bundle = 50;
    private const double UsualPerMs = 100d;
    private const double ShortestMs = 0.01d;
    private const long Percent = 100L;
    private static readonly Dictionary<ZDOID, uint> Numbers = new();
    private static readonly Queue<ZDOID> Waiting = new();
    private static readonly Stopwatch Watch = new();
    private static List<ZDOID> _last = new();
    private static int _lastReady;
    private static double _perMs = UsualPerMs;
    private static bool _refused;
    private static SaveTable[] _tables;

    /// <summary>Percent of the objects of the last save that were ready before it.</summary>
    internal static int LastPercent { get; private set; }

    internal static void Round(float now)
    {
        double left = Game.instance == null ? 0d : Game.m_saveInterval - Game.instance.m_saveTimer;
        bool may = MayBegin(left);
        if (may && _tables == null && _last.Count > 0)
        {
            _tables = SaveCopy.Tables();
            _last.ForEach(Waiting.Enqueue);
        }

        if (may && Waiting.Count > 0)
        {
            Prepare(SaveLead.Share(Waiting.Count, _perMs, left, Time.unscaledDeltaTime));
        }

        if (RuleLog.Due("SaveAhead.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SaveAhead.Round", RuleLog.DetailSeconds, $"SaveAhead.Round: at {now:0}s, save in " +
                                                                    $"{left:0}s, {Numbers.Count} ready, " +
                                                                    $"{Waiting.Count} waiting");
        }
    }

    private static bool MayBegin(double left)
    {
        return RuleLog.Decision("SaveAhead.MayBegin",
            !_refused && SaveCopy.IsProven && ZNet.instance.IsServer() && SaveLead.Begins(left));
    }

    /// <summary>Was this object copied ahead, and did nothing in it change since?</summary>
    internal static bool IsReady(ZDO record)
    {
        return RuleLog.Decision("SaveAhead.IsReady",
            Numbers.TryGetValue(record.m_uid, out uint number) && number == record.DataRevision);
    }

    /// <summary>
    ///     The save begins. Expected outcome: the tables with the prepared copies; none when there are none, or one of
    ///     them is not right. Then nothing counts as ready.
    /// </summary>
    internal static SaveTable[] Use(HashSet<ZDOID> ready)
    {
        int step = Math.Max(1, ready.Count / Samples);
        int wrong = _tables == null
            ? 0
            : ready.Where((_, place) => place % step == 0).Count(id => !Array.TrueForAll(_tables,
                table => table.IsStill(id)));
        if (wrong > 0)
        {
            _refused = true;
            ModLog.Warn($"World save: {wrong} prepared object(s) were not right. This save and all others of this " +
                        $"world are copied in one moment, as before.");
        }

        if (_tables == null || wrong > 0)
        {
            ready.Clear();
        }

        _lastReady = ready.Count;
        SavingAheadFeature.Ahead.Counter.Count(ready.Count > 0);
        ModLog.Verbose($"SaveAhead.Use: {ready.Count} ready, {wrong} wrong");
        return ready.Count > 0 ? _tables : Array.Empty<SaveTable>();
    }

    /// <summary>The save has its copy; the same objects are the best guess for the next one.</summary>
    internal static void Saved(IEnumerable<ZDOID> ids)
    {
        _tables = null;
        LastPercent = _last.Count == 0 ? 0 : (int)(Percent * _lastReady / _last.Count);
        _lastReady = 0;
        Numbers.Clear();
        Waiting.Clear();
        List<ZDOID> saved = SavingAheadFeature.IsOn && ids != null ? ids.ToList() : null;
        // a save that had nothing to write says nothing about the next one
        if (saved == null)
        {
            _last = new List<ZDOID>();
        }
        else if (saved.Count > 0)
        {
            _last = saved;
        }
        else
        {
            // the list from before stays
        }

        ModLog.Verbose($"SaveAhead.Saved: {_last.Count} object(s) are prepared for the next save");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SaveAhead.Forget: {Numbers.Count} ready, refused={_refused}");
        Saved(null);
        _refused = false;
        _perMs = UsualPerMs;
    }

    private static void Prepare(double share)
    {
        Watch.Restart();
        int done = 0;
        while (Waiting.Count > 0 && (done % Bundle != 0 || Watch.Elapsed.TotalMilliseconds < share))
        {
            ZDOID id = Waiting.Dequeue();
            ZDO record = ZDOMan.instance.GetZDO(id);
            if (record != null)
            {
                Array.ForEach(_tables, table => table.Prepare(id));
                Numbers[id] = record.DataRevision;
            }

            done++;
        }

        _perMs = done / Math.Max(ShortestMs, Watch.Elapsed.TotalMilliseconds);
        if (RuleLog.Due("SaveAhead.Prepare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SaveAhead.Prepare", RuleLog.DetailSeconds, $"SaveAhead.Prepare: {done} in {share:0.0}ms");
        }
    }
}
