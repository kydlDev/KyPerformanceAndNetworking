// DepositFalls.cs - A deposit looks once per frame what still holds, and falls over several frames (EXT-01, CRW-07).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>
///     A deposit looks once per frame what still holds, however many parts broke in it, and falls over several frames
///     (EXT-01, CRW-07). In the game the last hit on a large deposit breaks up to a hundred parts in one frame, each
///     with its effects and its ore. The same parts break here, with the same ore.
/// </summary>
internal static class DepositFalls
{
    private const double FrameMs = 3d;

    private static readonly Action<MineRock5> Look =
        AccessTools.MethodDelegate<Action<MineRock5>>(AccessTools.Method(typeof(MineRock5), "CheckSupport"));

    private static readonly Func<MineRock5, int, HitData, bool> Break =
        AccessTools.MethodDelegate<Func<MineRock5, int, HitData, bool>>(AccessTools.Method(typeof(MineRock5),
            "DamageArea"));

    private static readonly HashSet<MineRock5> Asked = new();
    private static readonly Queue<(MineRock5 Deposit, int Part, HitData Hit)> Falling = new();
    private static readonly Stopwatch Clock = new();

    /// <summary>The game's own look runs now, and the parts it breaks are taken down.</summary>
    internal static bool Looking { get; private set; }

    /// <summary>Does this deposit still have to look what holds, or are parts of it falling?</summary>
    internal static bool IsBusy(MineRock5 deposit) =>
        Asked.Contains(deposit) || Falling.Any(one => one.Deposit == deposit);

    /// <summary>A part broke: the deposit looks at the end of the frame.</summary>
    internal static void Ask(MineRock5 deposit)
    {
        bool first = Asked.Add(deposit);
        MiningFeature.Falls.Counter.Count(first);
        if (RuleLog.Due("DepositFalls.Ask", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositFalls.Ask", RuleLog.DetailSeconds, $"DepositFalls.Ask: {deposit.name}, " +
                $"first={first}");
        }
    }

    /// <summary>The look found a part that nothing holds.</summary>
    internal static void Falls(MineRock5 deposit, int part, HitData hit)
    {
        Falling.Enqueue((deposit, part, hit));
        if (RuleLog.Due("DepositFalls.Falls", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositFalls.Falls", RuleLog.DetailSeconds, $"DepositFalls.Falls: {deposit.name} part " +
                $"{part}, {Falling.Count} waiting");
        }
    }

    internal static void Round(float now)
    {
        foreach (MineRock5 deposit in Asked.Count == 0 ? new List<MineRock5>() : Asked.ToList())
        {
            LookAt(deposit);
        }

        Asked.Clear();
        if (Falling.Count > 0)
        {
            double budget = SpareTime.Grant(WorkPriority.Medium, FrameMs, false);
            Clock.Restart();
            do
            {
                BreakNext();
            }
            while (Falling.Count > 0 && Clock.Elapsed.TotalMilliseconds < budget);

            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        }

        if (RuleLog.Due("DepositFalls.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositFalls.Round", RuleLog.DetailSeconds, $"DepositFalls.Round: at {now:0}s, " +
                $"{Falling.Count} part(s) waiting");
        }
    }

    /// <summary>The feature is switched off or the world ends: nothing is left hanging in the air.</summary>
    internal static void Finish()
    {
        ModLog.Verbose($"DepositFalls.Finish: {Asked.Count} deposit(s), {Falling.Count} part(s)");
        if (ZNetScene.instance == null)
        {
            Asked.Clear();
            Falling.Clear();
        }

        foreach (MineRock5 deposit in Asked.ToList())
        {
            LookAt(deposit);
        }

        Asked.Clear();
        while (Falling.Count > 0)
        {
            BreakNext();
        }
    }

    private static void LookAt(MineRock5 deposit)
    {
        Looking = true;
        try
        {
            if (deposit != null)
            {
                Look(deposit);
            }
        }
        finally
        {
            Looking = false;
        }

        if (RuleLog.Due("DepositFalls.LookAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositFalls.LookAt", RuleLog.DetailSeconds, $"DepositFalls.LookAt: {Falling.Count} " +
                $"part(s) fall");
        }
    }

    // the game's method itself looks whether the part is still there
    private static void BreakNext()
    {
        (MineRock5 deposit, int part, HitData hit) = Falling.Dequeue();
        ZNetView view = deposit == null ? null : deposit.GetComponent<ZNetView>();
        bool breaks = view != null && view.IsValid() && view.IsOwner() && Break(deposit, part, hit);
        if (RuleLog.Due("DepositFalls.BreakNext", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositFalls.BreakNext", RuleLog.DetailSeconds, $"DepositFalls.BreakNext: part {part}, " +
                $"returns {breaks}, {Falling.Count} left");
        }
    }
}
