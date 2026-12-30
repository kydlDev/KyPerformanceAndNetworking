// SweepTestHooks.cs - the DrakesTestLab hooks that switch single parts of the mod and measure them with and without.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that switch single parts of the mod and measure them with and without in the scene that is
///     there (user, 2026-12-29: proof instead of estimates). One line for each measurement goes into parts.csv in the
///     cache folder; _agent/tools/parts-verdict.py reads it.
/// </summary>
internal static class SweepTestHooks
{
    // the same halves in every run, so that two versions of the mod can be compared
    private const int Seed = 20261229;
    private const double Half = 0.5d;

    // everything else listens to them
    private const string Foundation = "FND-01";
    private static readonly Dictionary<string, bool> Switched = new();

    private static readonly Queue<string[]> Turns = new();
    private static readonly HashSet<string> Off = new();
    private static Sweeper _sweeper;
    private static string _scene;
    private static float _settle, _seconds;

    /// Switches one part, whatever the settings say. Returns its state.
    /// <summary>Every part a test has switched is as before that test.</summary>
    internal static void SwitchesBack()
    {
        foreach (KeyValuePair<string, bool> one in Switched.ToList())
        {
            UnitSwitch(one.Key, one.Value);
        }

        ModLog.Verbose($"SweepTestHooks.SwitchesBack: {Switched.Count} part(s)");
        Switched.Clear();
    }

    [TestHook("KyPerformanceAndNetworking.unitSwitch")]
    private static string UnitSwitch(string id, bool on)
    {
        var units = FeatureBook.All.Where(unit => unit.Id == id).ToList();
        if (units.Count > 0 && !Switched.ContainsKey(id))
        {
            Switched[id] = units[0].Wanted;
        }

        foreach (FeatureUnit unit in units)
        {
            unit.Wanted = on;
            unit.Signal(on ? FeatureSignal.SwitchedOn : FeatureSignal.SwitchedOff, "a test");
            FeatureBook.LookForRival(unit);
            FeatureBook.Enter(unit);
        }

        return units.Count == 0 ? $"{id} is unknown" : $"{id} {units[0].State}";
    }

    /// Measures parts: "all" that are on, "busy" ones that had something to do in this game, or names. Mixed: a random
    /// half of them is off, then the other half, so every turn tells something about every part. Not mixed: one after
    /// the other, without and with. Returns how many parts.
    [TestHook("KyPerformanceAndNetworking.sweepBegin")]
    private static int SweepBegin(string scene, string parts, bool mixed, int rounds, float settle, float seconds)
    {
        string[] ids = FeatureBook.All.Where(unit => LifecycleRules.IsAttached(unit.State))
            .Where(unit => !unit.Id.StartsWith(Foundation))
            .Where(unit => parts == "all" || (parts == "busy" && unit.Counter.Ever != (0L, 0L)) ||
                           parts.Split(' ').Contains(unit.Id)).Select(unit => unit.Id).Distinct().ToArray();
        _scene = scene;
        _settle = settle;
        _seconds = seconds;
        Turns.Clear();
        Off.Clear();
        var dice = new Dice(Seed);
        for (int round = 0; round < rounds; round++)
        {
            Plan(ids, mixed, round, dice);
        }

        _sweeper = new GameObject("KyPAN sweep").AddComponent<Sweeper>();
        ModLog.Info($"SweepTestHooks.SweepBegin: {scene}, {Turns.Count} turn(s) with {string.Join(" ", ids)}");
        return ids.Length;
    }

    /// How many turns are still to come; 0 = done, and every part is on again.
    [TestHook("KyPerformanceAndNetworking.sweepLeft")]
    private static int SweepLeft()
    {
        return _sweeper == null ? 0 : Turns.Count + 1;
    }

    // two turns are always a pair of opposites; every second pair begins with the other one, against a slow drift
    private static void Plan(string[] ids, bool mixed, int round, Dice dice)
    {
        var pairs = new List<(string[] One, string[] Other)>();
        if (mixed)
        {
            string[] half = ids.Where(_ => dice.Throw() < Half).ToArray();
            pairs.Add((half, ids.Except(half).ToArray()));
        }
        else
        {
            pairs.AddRange(ids.Select(id => (new[] { id }, Array.Empty<string>())));
        }

        foreach ((string[] one, string[] other) in pairs)
        {
            bool even = (round & 1) == 0;
            Turns.Enqueue(even ? one : other);
            Turns.Enqueue(even ? other : one);
        }
    }

    private static void End()
    {
        ModLog.Verbose($"SweepTestHooks.End: {_scene}");
        _sweeper = null;
    }

    private static void SwitchTo(string[] off)
    {
        foreach (string id in Off.Except(off).ToList())
        {
            UnitSwitch(id, true);
        }

        foreach (string id in off.Where(id => !Off.Contains(id)))
        {
            UnitSwitch(id, false);
        }

        Off.Clear();
        Off.UnionWith(off);
    }

    private static void Write(string line)
    {
        string folder = Path.Combine(Paths.CachePath, Plugin.ModName);
        Directory.CreateDirectory(folder);
        File.AppendAllText(Path.Combine(folder, "parts.csv"), line + Environment.NewLine);
    }

    internal sealed class Sweeper : MonoBehaviour
    {
        private int _collections, _frames, _limit, _sync, _turn;
        private float _from, _longest;
        private double _milliseconds;
        private string _name;

        internal void Start()
        {
            _name = $"{_scene} {KyClock.UtcNow.ToLocalTime():yyyy-MM-dd HH:mm:ss}";
            _sync = QualitySettings.vSyncCount;
            _limit = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Next();
        }

        internal void Update()
        {
            float since = Time.realtimeSinceStartup - _from;
            if (since < _settle)
            {
                _collections = GC.CollectionCount(0);
            }
            else if (since < _settle + _seconds)
            {
                float milliseconds = Time.unscaledDeltaTime * 1000f;
                _frames++;
                _milliseconds += milliseconds;
                _longest = Mathf.Max(_longest, milliseconds);
            }
            else
            {
                Tell();
                Next();
            }
        }

        internal void OnDestroy()
        {
            QualitySettings.vSyncCount = _sync;
            Application.targetFrameRate = _limit;
        }

        private void Tell()
        {
            if (_frames > 0)
            {
                Write(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.0000},{5:0.00},{6}", _name,
                    _turn, string.Join(" ", Off), _frames, _milliseconds / _frames, _longest,
                    GC.CollectionCount(0) - _collections));
            }

            _turn++;
        }

        private void Next()
        {
            bool more = Turns.Count > 0;
            SwitchTo(more ? Turns.Dequeue() : Array.Empty<string>());
            if (!more)
            {
                End();
                Destroy(gameObject);
            }

            _frames = 0;
            _milliseconds = 0d;
            _longest = 0f;
            _from = Time.realtimeSinceStartup;
        }
    }
}
