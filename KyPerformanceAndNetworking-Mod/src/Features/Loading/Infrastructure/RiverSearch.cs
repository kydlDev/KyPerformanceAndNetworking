// RiverSearch.cs - The lakes of a world, and between which of them a river can flow, on several cores (STR-20).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The lakes of a world, and between which of them a river can flow, on several cores (STR-20). The game stood
///     still for six seconds at every login while it looked for lakes, rivers and streams.
/// </summary>
internal static class RiverSearch
{
    // so many points are merged by the game too, before ours counts
    private const int Sample = 300;

    private static readonly Func<WorldGenerator, List<Vector2>, float, List<Vector2>> GameMerges =
        AccessTools.MethodDelegate<Func<WorldGenerator, List<Vector2>, float, List<Vector2>>>(
            AccessTools.Method(typeof(WorldGenerator), "MergePoints"));

    private static readonly Func<WorldGenerator, Vector2, Vector2, float, float, bool> GameAllows =
        AccessTools.MethodDelegate<Func<WorldGenerator, Vector2, Vector2, float, float, bool>>(
            AccessTools.Method(typeof(WorldGenerator), "IsRiverAllowed"));

    private static readonly Dictionary<(Vector2 From, Vector2 To), bool> Known = new();
    private static (WorldGenerator Land, float Step, float Limit) _asked;
    private static bool _gameAnswers;

    /// <summary>
    ///     Points near each other become one lake. Expected outcome: true; false leaves it to the game.
    /// </summary>
    internal static bool TryMerge(WorldGenerator land, List<Vector2> points, float range, out List<Vector2> merged)
    {
        merged = null;
        bool ours = !_gameAnswers && LandFormulas.AreTheGames(land);
        if (ours)
        {
            var clock = Stopwatch.StartNew();
            var sample = points.Take(Sample).ToList();
            List<Vector2> wanted = Asked(land, sample.ToList(), range);
            ours = LoadingFeature.WorldMap.Compare(Merge(sample, range).SequenceEqual(wanted),
                $"{sample.Count} points of lakes, {wanted.Count} left");
            merged = ours ? Merge(points, range) : null;
            ModLog.Info($"The lakes of the world: {points.Count} points in {clock.ElapsedMilliseconds} ms, " +
                        $"right={ours}, {merged?.Count} lake(s).");
        }

        ModLog.Verbose($"RiverSearch.TryMerge: {points.Count} point(s), returns {ours}");
        return ours;
    }

    /// <summary>
    ///     The game is about to ask for every lake around this one whether a river can flow there. All answers are
    ///     calculated at once, and kept: it asks the same again for each river of this lake.
    /// </summary>
    internal static void Look(WorldGenerator land, List<Vector2> lakes, Vector2 from, (float Far, float Limit) most,
        float step)
    {
        (WorldGenerator, float, float) asked = (land, step, most.Limit);
        if (_asked != asked)
        {
            _asked = asked;
            Known.Clear();
        }

        Vector2[] open = LandFormulas.AreTheGames(land)
            ? lakes.Where(to => to != from && Vector2.Distance(from, to) < most.Far && !Known.ContainsKey((from, to)))
                .Distinct().ToArray()
            : Array.Empty<Vector2>();
        bool[] allowed = new bool[open.Length];
        Parallel.For(0, open.Length, LandFormulas.Cores,
            i => allowed[i] = GameAllows(land, from, open[i], step, most.Limit));
        for (int i = 0; i < open.Length; i++)
        {
            Known[(from, open[i])] = allowed[i];
        }

        if (RuleLog.Due("RiverSearch.Look", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RiverSearch.Look", RuleLog.StatusSeconds,
                $"RiverSearch.Look: {open.Length} new of {lakes.Count} lake(s), {Known.Count} known");
        }
    }

    // also asked by the threads that calculate the answers: no line in the log
    internal static bool TryAnswer(Vector2 from, Vector2 to, out bool allowed)
    {
        return Known.TryGetValue((from, to), out allowed);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RiverSearch.Forget: {Known.Count} answer(s)");
        Known.Clear();
        _asked = default;
        LandFormulas.Forget();
        StreamSearch.Forget();
    }

    private static List<Vector2> Asked(WorldGenerator land, List<Vector2> points, float range)
    {
        _gameAnswers = true;
        try
        {
            List<Vector2> answer = GameMerges(land, points, range);
            ModLog.Verbose($"RiverSearch.Asked: the game returns {answer.Count} lake(s)");
            return answer;
        }
        finally
        {
            _gameAnswers = false;
        }
    }

    private static List<Vector2> Merge(List<Vector2> points, float range)
    {
        var merged = PointMerge.Merge(points.Select(one => one.x).ToArray(), points.Select(one => one.y).ToArray(),
            range, Metres).Select(one => new Vector2(one.East, one.North)).ToList();
        ModLog.Verbose($"RiverSearch.Merge: {points.Count} point(s), returns {merged.Count}");
        return merged;
    }

    private static float Metres(float east, float north, float otherEast, float otherNorth)
    {
        return RuleLog.Decision("RiverSearch.Metres",
            Vector2.Distance(new Vector2(east, north), new Vector2(otherEast, otherNorth)));
    }
}
