// EveryFrameBenchmarks.cs - BenchmarkDotNet benchmarks of small rules that run in every frame.

using System;
using System.Linq;
using BenchmarkDotNet.Attributes;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Motion.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using MotionSpot = KyPerformanceAndNetworking.Features.Motion.Domain.Spot;

namespace KyPerformanceAndNetworking.Tests.Benchmarks;

/// Small rules that run in every frame, each in the amount of one frame in a very large base with ten players.
[MemoryDiagnoser]
public class EveryFrameBenchmarks
{
    private const int Blocks = 1200;
    private const int Players = 10;
    private const int Flakes = 1000;
    private const int Creatures = 200;
    private const int Turns = 40;

    private readonly FrameBudget _budget = new();
    private readonly NearestFirst<string> _enemies = new();
    private readonly PathMapRules _paths = new();
    private readonly RoofGrid _roofs = new();
    private readonly SendSchedule<string> _schedule = new();
    private (int X, int Y, int Z)[] _cells;
    private float[] _distances;
    private float[] _ground;
    private string[] _names;
    private double _now;
    private (float X, float Y, float Z)[] _places;
    private string[] _players;
    private Track<float>[] _tracks;

    [GlobalSetup]
    public void Setup()
    {
        RuleLog.Connect(_ => { }, () => false);
        var random = new Random(20261227);
        _cells = Enumerable.Range(0, Blocks).Select(i => (i % 24, i / 24 % 5, i / 120)).ToArray();
        _distances = Enumerable.Range(0, Creatures).Select(_ => (float)random.NextDouble() * 60f).ToArray();
        _names = Enumerable.Range(0, Creatures).Select(i => $"creature {i}").ToArray();
        _players = Enumerable.Range(0, Players).Select(i => $"player {i}").ToArray();
        _ground = Enumerable.Range(0, 65 * 65).Select(_ => 40f + (float)random.NextDouble() * 20f).ToArray();
        _places = Enumerable.Range(0, Flakes).Select(_ => ((float)random.NextDouble() * 40f,
            (float)random.NextDouble() * 10f, (float)random.NextDouble() * 40f)).ToArray();
        for (int i = 0; i < RoofGrid.Squares; i++)
        {
            _roofs.Put(RoofGrid.Square(i, 20f, 20f), 6f);
        }

        _tracks = Enumerable.Range(0, Players).Select(_ => new Track<float>()).ToArray();
        foreach (Track<float> track in _tracks)
        {
            for (int i = 0; i < 10; i++)
            {
                track.Add(i * 0.05d, new MotionSpot(i, 0f, 0f), new MotionSpot(1f, 0f, 0f), i, 1d);
            }
        }

        for (int i = 0; i < 100; i++)
        {
            _paths.Changed(i, i, 8f, 0d);
        }
    }

    // Runs: every frame. How far is every block of buildings?
    [Benchmark]
    public float Blocks_Distances()
    {
        float sum = 0f;
        for (int i = 0; i < Blocks; i++)
        {
            sum += CellRules.Distance(_cells[i], 100f, 40f, 100f);
        }

        return sum;
    }

    // Runs: every frame in a storm. Which of 1,000 flakes are below a roof?
    [Benchmark]
    public int Storm_BelowRoofs()
    {
        int below = 0;
        for (int i = 0; i < Flakes; i++)
        {
            below += _roofs.IsBelow(_places[i].X, _places[i].Y, _places[i].Z) ? 1 : 0;
        }

        return below;
    }

    // Runs: every frame. Where are ten other players now?
    [Benchmark]
    public float Players_Places()
    {
        float sum = 0f;
        for (int i = 0; i < Players; i++)
        {
            sum += _tracks[i].At(0.31d).Share;
        }

        return sum;
    }

    // Runs: every frame at the most. One monster looks for the nearest of 200 creatures
    [Benchmark]
    public string Monster_NearestEnemy()
    {
        _enemies.Clear();
        for (int i = 0; i < Creatures; i++)
        {
            _enemies.Add(_names[i], _distances[i]);
        }

        return _enemies.Take();
    }

    // Runs: every frame. Forty parts of the mod ask for time
    [Benchmark]
    public double Budget_OneFrame()
    {
        _budget.Open(12d, false);
        double sum = 0d;
        for (int i = 0; i < Turns; i++)
        {
            sum += _budget.Grant(WorkPriority.Medium, 0.2d, false);
            _budget.Spend(0.05d);
        }

        return sum;
    }

    // Runs: every frame. Which of ten players is sent something now?
    [Benchmark]
    public int Sending_WhoIsNext()
    {
        _now += 0.016d;
        int next = _schedule.Next(_players, _now);
        if (next >= 0)
        {
            _schedule.Served(_players[next], _now, 0.05d, true);
        }

        return next;
    }

    // Runs: every frame at the most. Must these nine path maps be made again?
    [Benchmark]
    public int Paths_AroundTheMonster()
    {
        int must = 0;
        for (int i = 0; i < 9; i++)
        {
            must += _paths.MustBuild(i % 3, i / 3, 25d, 40d) ? 1 : 0;
        }

        return must;
    }

    // Runs: loaded object. Is all water of one piece of land below its ground?
    [Benchmark]
    public bool Water_OnePieceOfLand()
    {
        return WaterBox.IsBuried(_ground, 0f, 30f, WaterBox.Reserve);
    }
}
