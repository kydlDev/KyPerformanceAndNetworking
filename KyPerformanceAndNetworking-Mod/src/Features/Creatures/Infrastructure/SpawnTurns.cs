// SpawnTurns.cs - Creatures that appear together are made one after the other (EXT-05).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>
///     Creatures that appear together are made one after the other (EXT-05), at least one per frame. In the game a
///     whole group of a raid is made in one frame. Same kinds, same number, same places.
/// </summary>
internal static class SpawnTurns
{
    private const double FrameMs = 2d;

    private static readonly Action<SpawnSystem, SpawnSystem.SpawnData, Vector3, bool> Make =
        AccessTools.MethodDelegate<Action<SpawnSystem, SpawnSystem.SpawnData, Vector3, bool>>(
            AccessTools.Method(typeof(SpawnSystem), "Spawn"));

    private static readonly Queue<(SpawnSystem Zone, SpawnSystem.SpawnData Kind, Vector3 Place, bool Raid)> Waiting =
        new();

    private static readonly Stopwatch Clock = new();

    /// <summary>Our own turn runs now: the game's method does its work.</summary>
    internal static bool Making { get; private set; }

    internal static void Add(SpawnSystem zone, SpawnSystem.SpawnData kind, Vector3 place, bool raid)
    {
        Waiting.Enqueue((zone, kind, place, raid));
        ModLog.Verbose($"SpawnTurns.Add: {kind.m_prefab.name}, raid={raid}, {Waiting.Count} waiting");
    }

    /// <summary>Will one of this kind appear near the place in a moment?</summary>
    internal static bool Expects(GameObject prefab, Vector3 center, float distance)
    {
        bool expects = Waiting.Any(one =>
            one.Kind.m_prefab == prefab && Utils.DistanceXZ(one.Place, center) < distance);
        if (RuleLog.Due("SpawnTurns.Expects", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnTurns.Expects", RuleLog.DetailSeconds, $"SpawnTurns.Expects: {prefab.name}, returns " +
                                                                       $"{expects}");
        }

        return expects;
    }

    internal static void Round(float now)
    {
        if (Waiting.Count > 0)
        {
            double budget = SpareTime.Grant(WorkPriority.Medium, FrameMs, false);
            Clock.Restart();
            do
            {
                Next();
            } while (Waiting.Count > 0 && Clock.Elapsed.TotalMilliseconds < budget);

            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        }

        if (RuleLog.Due("SpawnTurns.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnTurns.Round", RuleLog.DetailSeconds, $"SpawnTurns.Round: at {now:0}s, " +
                                                                     $"{Waiting.Count} waiting");
        }
    }

    /// <summary>The feature is switched off or the world ends.</summary>
    internal static void Finish()
    {
        ModLog.Verbose($"SpawnTurns.Finish: {Waiting.Count} waiting");
        while (Waiting.Count > 0 && ZNetScene.instance != null)
        {
            Next();
        }

        Waiting.Clear();
    }

    private static void Next()
    {
        (SpawnSystem zone, SpawnSystem.SpawnData kind, Vector3 place, bool raid) = Waiting.Dequeue();
        Making = true;
        try
        {
            // the zone may have been left in the meantime
            if (zone != null)
            {
                Make(zone, kind, place, raid);
            }
        }
        finally
        {
            Making = false;
        }

        CreaturesFeature.Turns.Counter.Count(zone != null);
        ModLog.Verbose($"SpawnTurns.Next: {kind.m_prefab.name} at {place}, {Waiting.Count} waiting");
    }
}
