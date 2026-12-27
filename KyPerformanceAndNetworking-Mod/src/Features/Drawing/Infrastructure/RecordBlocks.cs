// RecordBlocks.cs - Far buildings are seen before their pieces exist (REN-36). Off until the pictures are approved.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Far buildings are seen before their pieces exist (REN-36). The records of a base arrive long before this PC has
///     made an object of each; until then a far block is one model, made from the records alone. As soon as all of its
///     pieces stand there, the model goes.
/// </summary>
internal static class RecordBlocks
{
    private const int LooksPerFrame = 20;
    private const double PlayMs = 2d;
    private const double LoadingMs = 8d;
    private const long Megabyte = 1024L * 1024L;
    private const long MostMegabytes = 512L;

    private static readonly Dictionary<(int, int, int), RecordBlock> Blocks = new();
    private static readonly List<RecordBlock> InTurn = new();
    private static readonly Stopwatch Clock = new();
    private static RecordBlock _building;
    private static IEnumerator<int> _steps;
    private static int _next;

    /// <summary>Off by default: only a test switches it on.</summary>
    internal static bool On { get; private set; }

    internal static void Switch(bool on)
    {
        On = on;
        SceneBook.IsWaiting = on ? Tell : null;
        if (!on)
        {
            Forget();
        }

        ModLog.Info($"RecordBlocks.Switch: on={on}");
    }

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null)
        {
            Look();
            Build(camera, now);
        }

        if (RuleLog.Due("RecordBlocks.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlocks.Round", RuleLog.DetailSeconds, $"RecordBlocks.Round: {InTurn.Count} block(s)");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RecordBlocks.Forget: {InTurn.Count} block(s)");
        InTurn.ForEach(block => block.Destroy());
        InTurn.Clear();
        Blocks.Clear();
        _building = null;
        _steps = null;
        _next = 0;
    }

    internal static string Text()
    {
        string text = $"{InTurn.Count(block => block.IsShown)} of {InTurn.Count} far blocks drawn from records, " +
                      $"{InTurn.Sum(block => block.Missing)} piece(s) missing, " +
                      $"{InTurn.Sum(block => block.Bytes) / Megabyte} MB";
        ModLog.Verbose($"RecordBlocks.Text: {text}");
        return text;
    }

    // a record around the player waits for its object
    private static void Tell(ZDO record)
    {
        bool told = RecordParts.LookOf(record.GetPrefab()) != null;
        if (told)
        {
            Vector3 at = record.GetPosition();
            (int, int, int) place = CellRules.CellOf(at.x, at.y, at.z);
            if (!Blocks.TryGetValue(place, out RecordBlock block))
            {
                Blocks[place] = block = new RecordBlock(place);
                InTurn.Add(block);
            }

            block.Add(record, Time.time);
        }

        if (RuleLog.Due("RecordBlocks.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlocks.Tell", RuleLog.DetailSeconds, $"RecordBlocks.Tell: told={told}");
        }
    }

    // some blocks in each frame: one whose pieces all stand there has done its work
    private static void Look()
    {
        for (int i = 0; i < LooksPerFrame && InTurn.Count > 0; i++)
        {
            _next = _next + 1 < InTurn.Count ? _next + 1 : 0;
            RecordBlock block = InTurn[_next];
            if (block != _building && !block.Look())
            {
                block.Destroy();
                Blocks.Remove(block.Place);
                InTurn[_next] = InTurn[InTurn.Count - 1];
                InTurn.RemoveAt(InTurn.Count - 1);
            }
        }

        if (RuleLog.Due("RecordBlocks.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlocks.Look", RuleLog.DetailSeconds, $"RecordBlocks.Look: {_next} of {InTurn.Count}");
        }
    }

    private static void Build(Camera camera, float now)
    {
        // the pieces themselves come first: with 3 ms in every frame a base came up with 16 to 22 ms instead of 15
        bool loading = SpareTime.Loading;
        double budget = SpareTime.Grant(WorkPriority.Low, loading ? LoadingMs : PlayMs, loading);
        Clock.Restart();
        if (_building == null)
        {
            Vector3 eye = camera.transform.position;
            _building = InTurn.Sum(block => block.Bytes) < MostMegabytes * Megabyte ? Nearest(eye, now) : null;
            _steps = _building?.Build(CellRules.DetailFor(Metres(_building, eye)),
                Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
        }

        bool waits = false;
        while (_building != null && !waits && Clock.Elapsed.TotalMilliseconds < budget)
        {
            if (_steps.MoveNext())
            {
                waits = _steps.Current == BlockModel.Waits;
            }
            else
            {
                _building.Built();
                _building = null;
                _steps = null;
            }
        }

        SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        if (RuleLog.Due("RecordBlocks.Build", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlocks.Build", RuleLog.DetailSeconds, $"RecordBlocks.Build: budget {budget:0.0}ms, " +
                                                                       $"building={_building != null}");
        }
    }

    private static RecordBlock Nearest(Vector3 eye, float now)
    {
        RecordBlock nearest = InTurn
            .Where(block => RecordRules.IsDue(block.Missing, block.Shown, now - block.ChangedAt, Metres(block, eye)))
            .OrderBy(block => Metres(block, eye)).FirstOrDefault();
        return RuleLog.Decision("RecordBlocks.Nearest", nearest);
    }

    private static float Metres(RecordBlock block, Vector3 eye)
    {
        return RuleLog.Decision("RecordBlocks.Metres", CellRules.Distance(block.Place, eye.x, eye.y, eye.z));
    }
}
