// RecordBlocks.cs - Far buildings are seen before their pieces exist (REN-36). Off until the pictures are approved.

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
///     pieces stand there, the model goes. Behind a loading screen the blocks he will see are made at once and several
///     at a time, so the houses behind the nearest wall are there without the cost of their objects (user, 2026-12-27).
/// </summary>
internal static class RecordBlocks
{
    private const int LooksPerFrame = 20;
    private const double PlayMs = 2d;
    private const double LoadingMs = 40d;

    // the other threads join them, and behind a loading screen there are only about fifteen frames
    private const int MostLoading = 12;
    private const long Megabyte = 1024L * 1024L;
    private const long MostMegabytes = 1536L;

    private static readonly Dictionary<(int, int, int), RecordBlock> Blocks = new();
    private static readonly List<RecordBlock> InTurn = new();
    private static readonly Stopwatch Clock = new();
    private static readonly List<(RecordBlock Block, IEnumerator<int> Steps)> Building = new();
    private static int _next;

    /// <summary>Off by default: only a test switches it on.</summary>
    internal static bool On { get; private set; }

    internal static IEnumerable<RecordBlock> All => InTurn;

    internal static bool Has((int X, int Y, int Z) cell)
    {
        return RuleLog.Decision("RecordBlocks.Has", Blocks.ContainsKey(cell));
    }

    internal static bool TryFind((int X, int Y, int Z) cell, out RecordBlock block)
    {
        return RuleLog.Decision("RecordBlocks.TryFind", Blocks.TryGetValue(cell, out block));
    }

    internal static RecordBlock Make((int X, int Y, int Z) cell)
    {
        var block = new RecordBlock(cell);
        Blocks[cell] = block;
        InTurn.Add(block);
        if (RuleLog.Due("RecordBlocks.Make", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlocks.Make", RuleLog.DetailSeconds, $"RecordBlocks.Make: {cell}, {InTurn.Count}");
        }

        return block;
    }

    internal static void Switch(bool on)
    {
        On = on;
        SceneBook.Waits = on ? HeldBlocks.Takes : null;
        FirstPicture.IsSeen = on ? See : null;
        FirstPicture.IsModel = on ? IsModel : null;
        FirstPicture.Held = on ? HeldRecords : null;
        Arrival.LacksPicture = on ? Lacks : null;
        if (!on)
        {
            GiveBack();
            Forget();
        }

        ModLog.Info($"RecordBlocks.Switch: on={on}");
    }

    // what only a mesh stands for, and what waits for it, becomes real objects again, whoever switches it off
    private static void GiveBack()
    {
        int held = 0, later = 0;
        foreach (RecordBlock block in InTurn)
        {
            if (block.State == BlockState.Held)
            {
                HeldBlocks.Release(block);
                held++;
            }

            List<ZDO> waited = block.TakeLater();
            waited.ForEach(SceneBook.Again);
            later += waited.Count;
        }

        ModLog.Info($"RecordBlocks.GiveBack: {held} block(s) released, {later} thing(s) that waited for one");
    }

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null)
        {
            HeldBlocks.Round(now);
            Look(now);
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
        Building.Clear();
        HeldBlocks.Forget();
        _next = 0;
    }

    private static IEnumerable<ZDO> HeldRecords()
    {
        ModLog.Verbose($"RecordBlocks.HeldRecords: of {InTurn.Count} block(s)");
        return InTurn.Where(block => block.State == BlockState.Held).SelectMany(block => block.Records);
    }

    internal static string Text()
    {
        string text = $"{InTurn.Count(block => block.IsShown)} of {InTurn.Count} far blocks drawn from records, " +
                      $"{InTurn.Sum(block => block.Missing)} piece(s) missing, " +
                      $"{InTurn.Sum(block => block.Bytes) / Megabyte} MB; only a mesh: " +
                      $"{InTurn.Count(block => block.State == BlockState.Held)} block(s) with " +
                      $"{InTurn.Where(block => block.State == BlockState.Held).Sum(block => block.Missing)} " +
                      $"piece(s), {InTurn.Count(block => block.State == BlockState.Held && !block.IsShown)} of them " +
                      $"not seen yet; {HeldBlocks.Animals} animal(s) wait for a floor";
        ModLog.Verbose($"RecordBlocks.Text: {text}");
        return text;
    }

    // the pieces that will be seen when the loading screen goes away
    private static void See(List<ZDO> pieces)
    {
        foreach (ZDO record in pieces)
        {
            Vector3 at = record.GetPosition();
            if (Blocks.TryGetValue(CellRules.CellOf(at.x, at.y, at.z), out RecordBlock block))
            {
                block.See();
            }
        }

        ModLog.Verbose($"RecordBlocks.See: {pieces.Count} piece(s), {InTurn.Count(one => one.Seen > 0)} block(s)");
    }

    // a piece of a block that gets a model needs no object for the first picture
    private static bool IsModel(ZDO record, Vector3 eye)
    {
        Vector3 at = record.GetPosition();
        bool model = RecordParts.LookOf(record.GetPrefab()) != null &&
                     Blocks.TryGetValue(CellRules.CellOf(at.x, at.y, at.z), out RecordBlock block) &&
                     IsWanted(block, eye);
        return RuleLog.Decision("RecordBlocks.IsModel", model);
    }

    // far enough away, and enough pieces for a model
    private static bool IsWanted(RecordBlock block, Vector3 eye)
    {
        return RuleLog.Decision("RecordBlocks.IsWanted",
            RecordRules.IsDue(block.Missing, 0, double.MaxValue, Metres(block, eye)));
    }

    // is a block that will be seen still without its model?
    private static bool Lacks()
    {
        Vector3 eye = ZNet.instance.GetReferencePosition();
        int open = InTurn.Count(block => block.Seen > 0 && !block.IsShown && IsWanted(block, eye));
        return RuleLog.Decision("RecordBlocks.Lacks", open > 0 && HasRoom());
    }

    private static bool HasRoom()
    {
        return RuleLog.Decision("RecordBlocks.HasRoom",
            InTurn.Sum(block => block.Bytes) < MostMegabytes * Megabyte);
    }

    // some blocks in each frame: one whose pieces all stand there has done its work
    private static void Look(float now)
    {
        for (int i = 0; i < LooksPerFrame && InTurn.Count > 0; i++)
        {
            _next = _next + 1 < InTurn.Count ? _next + 1 : 0;
            RecordBlock block = InTurn[_next];
            if (!Building.Exists(one => one.Block == block) && IsDone(block, now))
            {
                HeldBlocks.Stands(block);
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

    // all of its pieces stand there; one that is not worth a mesh is made of pieces
    private static bool IsDone(RecordBlock block, float now)
    {
        block.Look();
        double quietFor = now - block.ChangedAt;
        if (block.State == BlockState.Held &&
            (RecordRules.IsTooSmall(block.Missing, quietFor) || (!block.IsShown && !HasRoom())))
        {
            HeldBlocks.Release(block);
        }

        bool empty = block.State == BlockState.Held && block.Missing == 0;
        bool done = empty || RecordRules.Next(block.State, false, block.Missing, quietFor) == BlockState.Real;
        return RuleLog.Decision("RecordBlocks.IsDone", done);
    }

    private static void Build(Camera camera, float now)
    {
        // the pieces themselves come first: with 3 ms in every frame a base came up with 16 to 22 ms instead of 15
        bool loading = SpareTime.Loading;
        double budget = SpareTime.Grant(WorkPriority.Low, loading ? LoadingMs : PlayMs, loading);
        Clock.Restart();

        // the camera comes to the new place later than the player
        Vector3 eye = loading ? ZNet.instance.GetReferencePosition() : camera.transform.position;
        float tangent = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        bool goesOn = true;
        while (goesOn && Clock.Elapsed.TotalMilliseconds < budget)
        {
            goesOn = Begin(eye, tangent, now, loading);
            for (int i = Building.Count - 1; i >= 0 && Clock.Elapsed.TotalMilliseconds < budget; i--)
            {
                goesOn |= Step(i, budget);
            }
        }

        SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        if (RuleLog.Due("RecordBlocks.Build", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlocks.Build", RuleLog.DetailSeconds, $"RecordBlocks.Build: budget {budget:0.0}ms, " +
                                                                       $"building={Building.Count}");
        }
    }

    // one more block; in play only one at a time
    private static bool Begin(Vector3 eye, float tangent, float now, bool loading)
    {
        bool room = Building.Count < (loading ? MostLoading : 1) && HasRoom();
        RecordBlock block = room ? Next(eye, now, loading) : null;
        if (block != null)
        {
            if (block.State == BlockState.Held)
            {
                block.FindSingles().ForEach(SceneBook.Again);
            }

            Building.Add((block, block.Build(CellRules.DetailFor(Metres(block, eye)), tangent)));
        }

        return RuleLog.Decision("RecordBlocks.Begin", block != null);
    }

    // goes on with one block until it waits for another thread; true when something was done
    private static bool Step(int i, double budget)
    {
        (RecordBlock block, IEnumerator<int> steps) = Building[i];
        bool did = false;
        bool goesOn = true;
        while (goesOn && Clock.Elapsed.TotalMilliseconds < budget)
        {
            bool more = steps.MoveNext();
            goesOn = more && steps.Current != BlockModel.Waits;
            did |= goesOn || !more;
            if (!more)
            {
                block.Built();
                Building.RemoveAt(i);
                if (!block.IsShown && block.State == BlockState.Held)
                {
                    // no mesh came out of it: nobody would see it
                    HeldBlocks.Release(block);
                }
            }
        }

        return RuleLog.Decision("RecordBlocks.Step", did);
    }

    // only those he can see from where he arrived: 315 of 433 blocks were made, most of them for nobody, and every
    // fourth frame took longer than 17 ms (2026-12-27). The one of which he sees most comes first
    private static RecordBlock Next(Vector3 eye, float now, bool loading)
    {
        RecordBlock next = InTurn
            .Where(block => (block.Seen > 0 || block.State == BlockState.Held) &&
                            !Building.Exists(one => one.Block == block) &&
                            IsDue(block, loading ? double.MaxValue : now - block.ChangedAt, Metres(block, eye)))
            .OrderByDescending(block => block.Seen).ThenBy(block => Metres(block, eye))
            .FirstOrDefault();
        return RuleLog.Decision("RecordBlocks.Next", next);
    }

    private static bool IsDue(RecordBlock block, double quietFor, float metres)
    {
        bool old = block.State == BlockState.Held && block.IsShown && metres >= RecordRules.Nearest &&
                   RecordRules.IsOld(block.IsChanged, block.IsCoarse(metres), quietFor);
        return RuleLog.Decision("RecordBlocks.IsDue",
            old || RecordRules.IsDue(block.Missing, block.Shown, quietFor, metres));
    }

    private static float Metres(RecordBlock block, Vector3 eye)
    {
        return RuleLog.Decision("RecordBlocks.Metres", CellRules.Distance(block.Place, eye.x, eye.y, eye.z));
    }
}
