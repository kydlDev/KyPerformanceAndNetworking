// CreationPacePatch.cs - How many near objects are created in one go follows from what they cost (STR-02).

using System;
using System.Diagnostics;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     How many near objects are created in one go follows from what they cost (STR-02). Which objects, and in which
///     order, stays the game's decision.
/// </summary>
[HarmonyPatch(typeof(ZNetScene), "CreateObjectsSorted")]
internal static class CreationPacePatch
{
    private static readonly CreationPace Pace = new();
    private static readonly Stopwatch Clock = new();

    internal static void Forget()
    {
        ModLog.Verbose($"CreationPacePatch.Forget: cost was {Pace.CostMs:0.000}ms");
        Pace.Clear();
    }

    internal static void Prefix(ref int maxCreatedPerFrame, out int __state)
    {
        __state = maxCreatedPerFrame;
        try
        {
            bool loading = SpareTime.Loading;
            double wanted = loading ? CreationPace.LoadingBudgetMs : CreationPace.PlayBudgetMs;
            maxCreatedPerFrame = Pace.Allowed(maxCreatedPerFrame, SpareTime.Grant(WorkPriority.High, wanted, false),
                loading);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"CreationPacePatch: keeps the game's {__state} - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Creation, ex);
        }

        if (RuleLog.Due("CreationPacePatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CreationPacePatch.Prefix", RuleLog.DetailSeconds,
                $"CreationPacePatch.Prefix: game={__state}, allowed={maxCreatedPerFrame}");
        }

        Clock.Restart();
    }

    internal static void Postfix(ref int created, int __state)
    {
        Pace.Learn(created, Clock.Elapsed.TotalMilliseconds);
        if (created > 0)
        {
            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
            LoadingFeature.Creation.Counter.Count(created > __state);
        }

        if (RuleLog.Due("CreationPacePatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CreationPacePatch.Postfix", RuleLog.DetailSeconds,
                $"CreationPacePatch.Postfix: created={created}, took={Clock.Elapsed.TotalMilliseconds:0.0}ms");
        }

        // the game counts far objects on from here with its own limit: without this they would wait for all near ones
        created = Math.Min(created, __state);
    }
}
