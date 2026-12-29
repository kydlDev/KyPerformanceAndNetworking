// CreationPacePatch.cs - How many near objects are created in one go follows from what they cost (STR-02).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     How many near objects are created in one go follows from what they cost (STR-02). Which objects, and in which
///     order, stays the game's decision. Written for Valheim 1.0.32; also a transpiler, because the game sorts and
///     counts inside the method.
/// </summary>
[HarmonyPatch(typeof(ZNetScene), "CreateObjectsSorted")]
internal static class CreationPacePatch
{
    // the game creates one in a hundred of all that wait, and it sees only the first ones of them now
    private const int CityShare = 100;

    private static readonly CreationPace Pace = new();
    private static readonly Stopwatch Clock = new();
    private static int _waiting;
    private static int _smallest;
    private static int _standing;

    /// <summary>So many come as fast as possible; a comparison may ask for all of them.</summary>
    internal static int Nearest { get; set; } = CreationPace.Nearest;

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
            maxCreatedPerFrame = Math.Max(SceneBook.Waiting / CityShare, Pace.Allowed(maxCreatedPerFrame,
                SpareTime.Grant(WorkPriority.High, wanted, false), loading));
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

        _smallest = __state;
        _waiting = 0;
        _standing = ZNetScene.instance.NrOfInstances();
        Clock.Restart();
    }

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        int sort = Only(code, "Sort", i => code[i].opcode == OpCodes.Callvirt &&
                                           code[i].operand is MethodInfo { Name: "Sort" });
        code[sort].opcode = OpCodes.Call;
        code[sort].operand = AccessTools.Method(typeof(CreationPacePatch), nameof(SortFirst));

        // created >= number: the number is replaced by one that ends the run when its time is over
        int number = Only(code, "the number of a run",
            i => i > sort && i + 1 < code.Count && EndsTheRun(code, i));
        code.Insert(number + 1,
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CreationPacePatch), nameof(MostNow))));
        code.Insert(number + 1, new CodeInstruction(OpCodes.Ldind_I4));
        code.Insert(number + 1, new CodeInstruction(OpCodes.Ldarg_3));
        ModLog.Verbose($"CreationPacePatch.Transpiler: sorts at {sort}, counts at {number} of {code.Count}");
        return code;
    }

    private static bool EndsTheRun(List<CodeInstruction> code, int i)
    {
        bool ends = code[i].IsLdloc() && code[i - 1].opcode == OpCodes.Ldind_I4 && code[i + 1].Branches(out _);
        return RuleLog.Decision("CreationPacePatch.EndsTheRun", ends);
    }

    internal static void SortFirst(List<ZDO> waiting, Comparison<ZDO> compare)
    {
        _waiting = Math.Max(waiting.Count, SceneBook.Waiting);

        // behind a loading screen the book gives them in their order, the nearest first; by kind the chest beside the
        // player came after all walls of the base
        bool ordered = SpareTime.Loading && SceneBook.IsOpen;
        if (!ordered)
        {
            FirstOnes.Sort(waiting, FirstOnes.Few, compare);
        }

        if (RuleLog.Due("CreationPacePatch.SortFirst", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CreationPacePatch.SortFirst", RuleLog.DetailSeconds, $"CreationPacePatch.SortFirst: " +
                $"{_waiting} waiting");
        }
    }

    // the game's number, or as many as there are already when the time of this run is over
    internal static int MostNow(int number, int created)
    {
        double time = SceneBook.CatchUpMs > 0d
            ? SceneBook.CatchUpMs
            : CreationPace.TimeFor(_waiting, _standing, Nearest, SceneBook.NearMissing);
        bool more = SpareTime.Loading ||
                    CreationPace.MayGoOn(created, _smallest, Clock.Elapsed.TotalMilliseconds, time);
        int room = Math.Max(0, SceneBook.Most - _standing);
        int result = Math.Min(room, more ? number : Math.Min(number, created));
        if (RuleLog.Due("CreationPacePatch.MostNow", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CreationPacePatch.MostNow", RuleLog.DetailSeconds, $"CreationPacePatch.MostNow: {created} " +
                                                                              $"of {number}, returns {result}");
        }

        return result;
    }

    private static int Only(List<CodeInstruction> code, string what, Predicate<int> fits)
    {
        var places = Enumerable.Range(1, code.Count - 1).Where(i => fits(i)).ToList();
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected {what} at one place, found {places.Count}");
        }

        ModLog.Verbose($"CreationPacePatch.Only: {what}, returns {places[0]}");
        return places[0];
    }

    internal static void Postfix(ref int created, int __state)
    {
        Pace.Learn(created, Clock.Elapsed.TotalMilliseconds);
        if (SpareTime.Loading)
        {
            Arrival.Created(created, Clock.Elapsed.TotalMilliseconds);
        }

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
