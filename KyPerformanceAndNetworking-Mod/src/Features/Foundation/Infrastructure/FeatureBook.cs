// FeatureBook.cs - Every feature in one list: errors, other mods, world start and end, and the report (FND-04, 05, 08).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     Every feature in one list (FND-04, FND-05, FND-08). The patches are static, so they reach their feature here.
/// </summary>
internal static class FeatureBook
{
    private const float MsPerSecond = Domain.Units.MsPerSecond;
    private const float ReportSeconds = 60f;
    private static readonly List<FeatureUnit> Units = new();
    private static readonly FrameTimes Frames = new();
    private static readonly LastLines Minutes = new();
    private static float _nextReport;
    private static (Action<float> Run, FeatureUnit Owner)[] _rounds = Array.Empty<(Action<float>, FeatureUnit)>();

    /// <summary>Every part of the mod, for the tests in the game.</summary>
    internal static IReadOnlyList<FeatureUnit> All => Units;

    /// <summary>The game methods and their owners, shared by all features.</summary>
    internal static HookRegistry Hooks { get; } = new();

    /// <summary>The lines of the last minutes, the newest at the end.</summary>
    internal static IReadOnlyCollection<string> LastMinutes => Minutes.All;

    /// <summary>The feature that begins to listen in this moment.</summary>
    internal static FeatureUnit Listening { get; set; }

    /// <summary>Is a world open? Other mods are only looked for then, because all of them have loaded.</summary>
    internal static bool InWorld { get; private set; }

    /// <summary>
    ///     Once a frame in a world, with the time since the start of the game. An error in one of them ends only the
    ///     feature it belongs to.
    /// </summary>
    internal static void Listen(Action<float> run)
    {
        _rounds = _rounds.Append((run, Listening)).ToArray();
        ModLog.Verbose($"FeatureBook.Listen: {_rounds.Length} round(s), the new one for {Listening?.Id}");
    }

    /// <summary>The end of <see cref="Listen" />.</summary>
    internal static void Quit(Action<float> run)
    {
        _rounds = _rounds.Where(round => round.Run != run).ToArray();
        ModLog.Verbose($"FeatureBook.Quit: {_rounds.Length} round(s) left");
    }

    internal static FeatureUnit Add(FeatureUnit unit)
    {
        Units.Add(unit);
        ModLog.Verbose($"FeatureBook.Add: {unit.Id}, now {Units.Count} feature(s)");
        return unit;
    }

    /// <summary>
    ///     A patch threw an error: its feature is off until the game is started again, and the game's own way goes on.
    /// </summary>
    internal static void Fail(FeatureUnit unit, Exception error)
    {
        ModLog.Verbose($"FeatureBook.Fail: {unit.Id} - {error}");
        unit.Signal(FeatureSignal.ErrorThrown, $"{error.GetType().FullName}: {error.Message}");
    }

    /// <summary>Stands down when another mod replaces one of the feature's game methods.</summary>
    internal static void LookForRival(FeatureUnit unit)
    {
        string rival = LifecycleRules.IsAttached(unit.State) ? unit.FindRival() : null;
        ModLog.Verbose($"FeatureBook.LookForRival: {unit.Id}, rival={rival ?? "<none>"}");
        if (rival != null)
        {
            unit.Signal(FeatureSignal.ConflictFound, rival);
        }
    }

    /// <summary>
    ///     The player changed his mind about other mods. Expected outcome: it counts at once in this world.
    /// </summary>
    internal static void AskAgain(object sender, EventArgs change)
    {
        FeatureUnit[] asked = InWorld ? Units.Where(unit => unit.Wanted).ToArray() : Array.Empty<FeatureUnit>();
        foreach (FeatureUnit unit in asked)
        {
            bool stoodDown = unit.State == FeatureState.StoodDown;
            if (stoodDown)
            {
                unit.Signal(FeatureSignal.SwitchedOff, null);
                unit.Signal(FeatureSignal.SwitchedOn, null);
            }

            LookForRival(unit);
            if (stoodDown)
            {
                Enter(unit);
            }
        }

        ModLog.Verbose($"FeatureBook.AskAgain: {asked.Length} feature(s)");
    }

    /// <summary>Lets a working feature do what it does once per world.</summary>
    internal static void Enter(FeatureUnit unit)
    {
        bool works = LifecycleRules.IsAttached(unit.State);
        ModLog.Verbose($"FeatureBook.Enter: {unit.Id}, works={works}");
        try
        {
            if (works)
            {
                unit.EnterWorld();
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"FeatureBook.Enter: {unit.Id} - {ex.GetType().FullName}: {ex.Message}");
            Fail(unit, ex);
        }
    }

    internal static void WorldOpened()
    {
        InWorld = true;
        _nextReport = 0f;
        foreach (FeatureUnit unit in Units.Where(unit => unit.Wanted))
        {
            unit.Signal(FeatureSignal.SwitchedOn, null);
            LookForRival(unit);
            Enter(unit);
        }

        ModLog.Info($"Features in this world: {string.Join(", ", Units.Select(unit => $"{unit.Id} {unit.State}"))}");
    }

    internal static void WorldClosed()
    {
        InWorld = false;
        OtherMods.Forget();
        ModLog.Verbose($"FeatureBook.WorldClosed: tells {Units.Count} feature(s)");
        foreach (FeatureUnit unit in Units)
        {
            unit.Signal(FeatureSignal.WorldClosed, null);
        }
    }

    /// <summary>The patches that are off on purpose now, for the test recorder.</summary>
    internal static IReadOnlyList<string> SwitchedOffPatches()
    {
        string[] names = Units.Where(unit => unit.OffOnPurpose).SelectMany(unit => unit.PartNames).ToArray();
        ModLog.Verbose($"FeatureBook.SwitchedOffPatches: returns {names.Length} of {Units.Count} feature(s)");
        return names;
    }

    /// <summary>The features that should work and do not. Expected outcome: none.</summary>
    internal static IReadOnlyList<string> Broken()
    {
        string[] broken = Units.Where(unit => !LifecycleRules.IsAttached(unit.State) && !unit.OffOnPurpose)
            .Select(unit => $"{unit.Id} {unit.State}: {unit.Reason}").ToArray();
        ModLog.Verbose($"FeatureBook.Broken: returns {string.Join(", ", broken)} of {Units.Count} feature(s)");
        return broken;
    }

    /// <summary>One line for every feature, for the status command.</summary>
    internal static IReadOnlyList<string> Status()
    {
        var lines = Units.Select(unit =>
            $"{unit.Id}: {unit.State}, {unit.Counter.Done} done, {unit.Counter.Skipped} skipped, {unit.Compared} " +
            $"compared - {unit.Reason}").ToList();
        lines.Insert(0, $"{lines.Count} features, {SpareTime.Text()}, {FrameWatch.Text()}");
        ModLog.Verbose($"FeatureBook.Status: returns {lines.Count} line(s)");
        return lines;
    }

    /// <summary>Writes one line a minute with what every working feature did.</summary>
    internal static void Tick(float now)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("FeatureBook.Tick", RuleLog.DetailSeconds))
        {
            ModLog.Every("FeatureBook.Tick", RuleLog.DetailSeconds,
                $"FeatureBook.Tick: {Units.Count} feature(s), next report in {_nextReport - now:0}s");
        }

        Frames.Add(Time.unscaledDeltaTime * MsPerSecond);
        FrameWatch.Frame(now);
        WriteThreadNotes();
        RunRounds(now);
        if (now >= _nextReport)
        {
            Report(now);
        }
    }

    private static void WriteThreadNotes()
    {
        while (ThreadNotes.TryTake(out (bool Warns, string Line) note))
        {
            if (note.Warns)
            {
                ModLog.Warn(note.Line);
            }
            else
            {
                ModLog.Verbose(note.Line);
            }
        }
    }

    // a feature that fails here is taken out of the list, which is a new one then
    private static void RunRounds(float now)
    {
        foreach ((Action<float> run, FeatureUnit owner) in _rounds)
        {
            try
            {
                run(now);
            }
            catch (Exception ex)
            {
                ModLog.Warn($"FeatureBook.RunRounds: {run.Method.DeclaringType?.Name} - {ex.GetType().FullName}: " +
                            $"{ex.Message}");
                Quit(run);
                if (owner != null)
                {
                    Fail(owner, ex);
                }
            }
        }

        if (RuleLog.Due("FeatureBook.RunRounds", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FeatureBook.RunRounds", RuleLog.DetailSeconds,
                $"FeatureBook.RunRounds: {_rounds.Length} round(s)");
        }
    }

    // every part that notes reasons, so far the blocks of buildings
    private static string SceneryReasons()
    {
        string text = string.Join("; ", Units.Select(unit => (unit.Id, Text: unit.Counter.TakeReasons()))
            .Where(one => one.Text.Length > 0).Select(one => $"{one.Id} {one.Text}"));
        return RuleLog.Decision("FeatureBook.SceneryReasons", text);
    }

    private static void Report(float now)
    {
        bool first = _nextReport <= 0f;
        _nextReport = now + ReportSeconds;
        ModLog.Verbose($"Asked for again without a change: " +
                       $"{WorkCounter.WorstRepeats(Units.Select(unit => (unit.Id, unit.Counter)))}");
        ModLog.Verbose($"Blocks of buildings were made anew because: {SceneryReasons()}");
        MemoryWatch.Count();
        var working = Units.Where(unit => LifecycleRules.IsAttached(unit.State)).ToList();
        int idle = working.Count(unit => unit.Counter.IsIdle);
        string work = string.Join("; ", working.Where(unit => !unit.Counter.IsIdle)
            .Select(unit => $"{unit.Id} {unit.Counter.TakeText()}"));
        if (CheckMode.On)
        {
            string compared = string.Join(", ", Units.Where(unit => unit.Compared > 0)
                .Select(unit => $"{unit.Id} {unit.Compared}"));
            ModLog.Info($"Check mode, results compared with the game: {(compared.Length == 0 ? "none" : compared)}");
        }

        ModLog.Verbose($"FeatureBook.Report: first={first}, next in {ReportSeconds:0}s");
        (int frames, float usual, float bad, float worst) = Frames.Take();
        if (!first)
        {
            string line = $"Last {ReportSeconds:0} s: {frames} frames, usual {usual:0.0} ms, worst hundredth from " +
                          $"{bad:0.0} ms, longest {worst:0} ms; {FrameWatch.Text()}; {MemoryWatch.Text()}; " +
                          $"{(work.Length == 0 ? "nothing to do" : work)}; {idle} more without work";
            Minutes.Add($"{KyClock.UtcNow.ToLocalTime():HH:mm} {line}");
            ModLog.Info(line);
        }
    }
}
