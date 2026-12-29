// NewLand.cs - The plants of new land are placed over several frames, with exactly the same result (STR-32).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The plants of new land are placed over several frames, with exactly the same result (STR-32). The game begins
///     its luck anew for every kind of plant, so one kind after the other gives the same land as all in one frame. The
///     game's own method places them; it only gets one kind at a time.
/// </summary>
internal static class NewLand
{
    // the areas without plants are of a type the game keeps to itself, so the call goes by name
    private static readonly MethodInfo Place = AccessTools.Method(typeof(ZoneSystem), "PlaceVegetation");

    private static readonly List<GameObject> NoGhosts = new();
    private static readonly List<ZoneSystem.ZoneVegetation> One = new() { null };
    private static readonly Stopwatch Watch = new();
    private static Job _job;
    private static bool _own;

    /// <summary>Are plants of new land on their way?</summary>
    internal static bool Works => _job != null;

    /// <summary>
    ///     The game wants to place all plants of new land now. Expected outcome: true when they come over the next
    ///     frames; false leaves it to the game.
    /// </summary>
    internal static bool TryBegin(ZoneSystem zones, Vector2s zone, Vector3 centre, Transform root, Heightmap ground,
        IList clear, ZoneSystem.SpawnMode mode)
    {
        bool begins = !_own && LandPace.Spreads(mode == ZoneSystem.SpawnMode.Full, Plays(), Away(zone));
        if (begins)
        {
            Finish("the next land begins");
            var kinds = zones.m_vegetation
                .Where(kind => kind.m_enable && ground.HaveBiome(kind.m_biome)).ToList();
            _job = new Job(zone, centre, root, ground,
                (IList)Activator.CreateInstance(clear.GetType(), clear), kinds);
        }

        if (!_own)
        {
            LandUnits.Plants.Counter.Count(begins);
        }

        if (RuleLog.Due("NewLand.TryBegin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewLand.TryBegin", RuleLog.DetailSeconds,
                $"NewLand.TryBegin: {zone.x}/{zone.y}, {mode}, own={_own}, returns {begins}");
        }

        return begins;
    }

    internal static void Round(float now)
    {
        Watch.Restart();
        while (_job != null && LandPace.GoesOn(_job.Done, _job.Kinds.Count, Watch.Elapsed.TotalMilliseconds,
                   Time.realtimeSinceStartupAsDouble - _job.Began))
        {
            Step();
        }

        EndWhenDone();
        if (RuleLog.Due("NewLand.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewLand.Round", RuleLog.DetailSeconds, $"NewLand.Round: at {now:0}s, works={_job != null}");
        }
    }

    /// <summary>Everything that is left at once: before other land, before a save, before a loading screen.</summary>
    internal static void Finish(string why)
    {
        int left = _job == null ? 0 : _job.Kinds.Count - _job.Done;
        while (_job != null && _job.Done < _job.Kinds.Count)
        {
            Step();
        }

        EndWhenDone();
        if (left > 0)
        {
            ModLog.Verbose($"NewLand.Finish: {left} kind(s) at once, because {why}");
        }

        if (RuleLog.Due("NewLand.Finish", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewLand.Finish", RuleLog.DetailSeconds, $"NewLand.Finish: {why}, {left} kind(s)");
        }
    }

    internal static void Forget()
    {
        Finish("the part is switched off or the world ends");
        _job = null;
        ModLog.Verbose($"NewLand.Forget: nothing waits, own={_own}");
    }

    private static bool Plays()
    {
        Player player = Player.m_localPlayer;
        return RuleLog.Decision("NewLand.Plays", player != null && !player.IsTeleporting() &&
                                                 !Hud.instance.m_loadingScreen.isActiveAndEnabled);
    }

    private static int Away(Vector2s zone)
    {
        Vector2s here = ZoneSystem.GetZone(ZNet.instance.GetReferencePosition());
        return RuleLog.Decision("NewLand.Away", Math.Max(Math.Abs(here.x - zone.x), Math.Abs(here.y - zone.y)));
    }

    // one kind of plant, by the game itself; one that fails is left out, the others still come
    private static void Step()
    {
        ZoneSystem zones = ZoneSystem.instance;
        ZoneSystem.ZoneVegetation kind = _job.Kinds[_job.Done];
        _job.Done++;
        bool there = zones != null && _job.Root != null && _job.Ground != null;
        if (there)
        {
            List<ZoneSystem.ZoneVegetation> all = zones.m_vegetation;
            try
            {
                _own = true;
                One[0] = kind;
                zones.m_vegetation = One;
                Place.Invoke(zones, new object[]
                {
                    _job.Zone, _job.Centre, _job.Root, _job.Ground, _job.Clear, ZoneSystem.SpawnMode.Full, NoGhosts
                });
            }
            catch (Exception ex)
            {
                ModLog.Warn($"New land {_job.Zone.x}/{_job.Zone.y}: {kind.m_name} could not be placed - " +
                            $"{(ex.InnerException ?? ex).GetType().FullName}: {(ex.InnerException ?? ex).Message}");
            }
            finally
            {
                zones.m_vegetation = all;
                _own = false;
            }
        }

        if (RuleLog.Due("NewLand.Step", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewLand.Step", RuleLog.DetailSeconds, $"NewLand.Step: {kind.m_name}, there={there}");
        }
    }

    private static void EndWhenDone()
    {
        if (_job != null && _job.Done >= _job.Kinds.Count)
        {
            ModLog.Verbose($"NewLand: {_job.Zone.x}/{_job.Zone.y} has its {_job.Kinds.Count} kind(s) of plants after " +
                           $"{Time.realtimeSinceStartupAsDouble - _job.Began:0.000}s");
            _job = null;
        }
    }

    private sealed class Job
    {
        internal Job(Vector2s zone, Vector3 centre, Transform root, Heightmap ground, IList clear,
            List<ZoneSystem.ZoneVegetation> kinds)
        {
            (Zone, Centre, Root, Ground, Clear, Kinds) = (zone, centre, root, ground, clear, kinds);
            Began = Time.realtimeSinceStartupAsDouble;
            ModLog.Verbose($"NewLand.Job: {zone.x}/{zone.y}, {kinds.Count} kind(s)");
        }

        internal Vector2s Zone { get; }

        internal Vector3 Centre { get; }

        internal Transform Root { get; }

        internal Heightmap Ground { get; }

        internal IList Clear { get; }

        internal List<ZoneSystem.ZoneVegetation> Kinds { get; }

        internal double Began { get; }

        internal int Done { get; set; }
    }
}
