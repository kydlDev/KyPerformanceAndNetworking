// WorkTestHooks.cs - the DrakesTestLab hooks that tell how often a part worked and how often it left work out.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that tell how often a part worked and how often it left work out (user, 2026-12-29: every
///     setting and every change is proven in the game).
/// </summary>
internal static class WorkTestHooks
{
    private const float Percent = 100f;
    private static (long Done, long Skipped) _before;
    private static readonly Dictionary<string, (long Done, long Skipped)> AllBefore = new();
    private static string _id;

    /// From now on the work of all parts is counted, see partsIdle. Returns how many parts there are.
    [TestHook("KyPerformanceAndNetworking.partsBegin")]
    private static int PartsBegin()
    {
        AllBefore.Clear();
        foreach (FeatureUnit unit in FeatureBook.All)
        {
            AllBefore[unit.Id] = unit.Counter.Ever;
        }

        return AllBefore.Count;
    }

    /// Which of these parts (their names with blanks between them) did nothing since partsBegin: neither work nor
    /// leaving work out. Returns "none" when all of them acted.
    [TestHook("KyPerformanceAndNetworking.partsIdle")]
    private static string PartsIdle(string ids)
    {
        string[] wanted = ids.Split(' ');
        var idle = wanted.Where(id =>
        {
            FeatureUnit unit = FeatureBook.All.FirstOrDefault(one => one.Id == id);
            return unit == null || (AllBefore.TryGetValue(id, out (long, long) before) && unit.Counter.Ever == before);
        }).ToList();
        string result = idle.Count == 0 ? "none" : string.Join(" ", idle);
        ModLog.Info($"WorkTestHooks.PartsIdle: {wanted.Length} part(s), idle: {result}");
        return result;
    }

    /// From now on the work of this part is counted. Returns its state.
    [TestHook("KyPerformanceAndNetworking.workBegin")]
    private static string WorkBegin(string id)
    {
        _id = id;
        _before = Unit().Counter.Ever;
        return $"{id} {Unit().State}";
    }

    /// How often the part worked since workBegin.
    [TestHook("KyPerformanceAndNetworking.workDone")]
    private static int WorkDone()
    {
        return (int)(Unit().Counter.Ever.Done - _before.Done);
    }

    /// How many pieces the part saw since workBegin: done by the mod or left to the game.
    [TestHook("KyPerformanceAndNetworking.workSeen")]
    private static int WorkSeen()
    {
        int seen = WorkDone() + WorkLeftOut();
        ModLog.Info($"WorkTestHooks.WorkSeen: {_id}, returns {seen}");
        return seen;
    }

    /// How often the part left work out since workBegin.
    [TestHook("KyPerformanceAndNetworking.workLeftOut")]
    private static int WorkLeftOut()
    {
        return (int)(Unit().Counter.Ever.Skipped - _before.Skipped);
    }

    /// Percent of all chances in which the part worked since workBegin; -1 when there was none.
    [TestHook("KyPerformanceAndNetworking.workPercent")]
    private static int WorkPercent()
    {
        int all = WorkDone() + WorkLeftOut();
        int percent = all == 0 ? -1 : (int)(100L * WorkDone() / all);
        ModLog.Info($"WorkTestHooks.WorkPercent: {_id}, {WorkDone()} of {all}, returns {percent}");
        return percent;
    }

    /// What is left of one fire in percent: "light", "glow" or "flame"; rank 0 is the nearest fire.
    [TestHook("KyPerformanceAndNetworking.fireLeft")]
    private static int FireLeft(string part, int rank)
    {
        (float light, float glow, float flame) = CrowdedFires.At(rank);
        float left = part switch
        {
            "light" => light,
            "glow" => glow,
            "flame" => flame,
            _ => throw new ArgumentException($"unknown part {part}")
        };
        ModLog.Info($"WorkTestHooks.FireLeft: {part} of fire {rank}, returns {left:0.000}");
        return (int)Math.Round(left * Percent);
    }

    /// The automatic world save comes in so many seconds. Returns them.
    [TestHook("KyPerformanceAndNetworking.saveSoon")]
    private static int SaveSoon(int seconds)
    {
        Game.instance.m_saveTimer = Game.m_saveInterval - seconds;
        return seconds;
    }

    /// Percent of the objects of the last world save that were copied before it.
    [TestHook("KyPerformanceAndNetworking.saveReady")]
    private static int SaveReady()
    {
        return SaveAhead.LastPercent;
    }

    private static FeatureUnit Unit()
    {
        return FeatureBook.All.FirstOrDefault(unit => unit.Id == _id) ??
               throw new ArgumentException($"unknown part {_id}");
    }
}
