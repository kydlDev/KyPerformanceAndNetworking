// BigBaseBenchmarks.cs - BenchmarkDotNet benchmarks of what our rules cost in a base of 117,600 objects.

using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Benchmarks;

/// What our rules cost in a base of 117,600 objects, in the amounts of one frame or one round there. The debug log is
/// connected as in the game and off, as every player has it.
[MemoryDiagnoser]
public class BigBaseBenchmarks
{
    private const int Objects = 117600;
    private const int Walls = 20000;
    private const int Things = 3000;
    private const int WearTurns = 2000;
    private const int Answers = 1000;
    private const int NewWalls = 100;
    private const float Town = 120f;

    private readonly ChangeGrid _changes = new();
    private readonly LookMemory _looks = new();
    private readonly WallMap _map = new();
    private readonly List<Record> _order = new(Objects);
    private readonly OccupiedZones<(int X, int Y)> _zones = new();
    private WallBox[] _boxes;
    private bool _debugLog;
    private (float X, float Z)[] _places;
    private Record[] _records;
    private WatchedThing[] _things;

    [GlobalSetup]
    public void Setup()
    {
        RuleLog.Connect(_ => { }, () => _debugLog);
        var random = new Random(20261226);
        float Next(float most) => (float)random.NextDouble() * most;
        _debugLog = false;
        _records = Enumerable.Range(0, Objects).Select(_ => new Record { Distance = Next(200f) }).ToArray();
        _places = Enumerable.Range(0, Objects).Select(_ => (Next(320f), Next(320f))).ToArray();
        _boxes = Enumerable.Range(0, Walls).Select(i =>
        {
            var middle = new Spot(Next(Town), Next(24f), Next(Town));
            var east = new Spot(1f, 0f, 0f);
            var north = new Spot(0f, 0f, 1f);
            bool turned = i % 2 == 0;
            return new WallBox(middle, turned ? north : east, new Spot(0f, 1f, 0f), turned ? east : north,
                new Spot(1f, 1f, 0.1f));
        }).ToArray();
        for (int i = 0; i < Walls; i++)
        {
            _map.Add(i, _boxes[i]);
        }

        _things = Enumerable.Range(0, Things).Select(_ => new WatchedThing
        {
            Box = new ThingBox(new Spot(Next(Town), Next(24f), Next(Town)), new Spot(0.4f, 0.4f, 0.4f))
        }).ToArray();
        for (int i = 0; i < Walls; i++)
        {
            _changes.Added(_places[i].X, _places[i].Z);
        }
    }

    // Runs: thousands of times in every frame. A thousand answers of a rule with the debug log off
    [Benchmark]
    public int Log_ThousandAnswers()
    {
        int sum = 0;
        for (int i = 0; i < Answers; i++)
        {
            sum += RuleLog.Decision("BigBaseBenchmarks.Answer", i);
        }

        return sum;
    }

    // Runs: on a thread of its own, up to ten times a second. What of 3,000 things is behind walls?
    [Benchmark]
    public int Walls_OneRound()
    {
        var eye = new Spot(60f, 12f, 60f);
        var soon = new Spot(61f, 12f, 60f);
        int changed = 0;
        for (int i = 0; i < Things; i++)
        {
            changed += _things[i].HasChanged(_map, eye, soon) ? 1 : 0;
        }

        return changed;
    }

    // Runs: while a base loads. 100 walls come and go
    [Benchmark]
    public int Walls_HundredNew()
    {
        for (int i = 0; i < NewWalls; i++)
        {
            _map.Add(Walls + i, _boxes[i]);
        }

        for (int i = 0; i < NewWalls; i++)
        {
            _map.Remove(Walls + i);
        }

        return _map.Pieces;
    }

    // Runs: when a base comes into reach. The nearest 2,000 of all come first
    [Benchmark]
    public float Loading_NearestFirst()
    {
        _order.Clear();
        _order.AddRange(_records);
        FirstOnes.Sort(_order, FirstOnes.Few, (one, other) => one.Distance.CompareTo(other.Distance));
        return _order[0].Distance;
    }

    // Runs: once a second while zones are left. Which zones still hold objects?
    [Benchmark]
    public bool Loading_ZonesInUse()
    {
        _zones.Begin(1, 1d);
        foreach ((float x, float z) in _places)
        {
            _zones.Add(((int)Math.Floor(x / 64f), (int)Math.Floor(z / 64f)));
        }

        return _zones.Holds((2, 2));
    }

    // Runs: in every frame, for the pieces whose wear is looked at
    [Benchmark]
    public int Wear_OneFrame()
    {
        int sum = 0;
        for (int i = 0; i < WearTurns; i++)
        {
            sum += _changes.NumberAt(_places[i].X, _places[i].Z);
            sum += PieceRest.MaySleep(1f, 1f, 60f, false) ? 1 : 0;
            sum += _looks.IsNew(i, 100f, 0f) ? 1 : 0;
        }

        return sum;
    }

    private sealed class Record
    {
        internal float Distance { get; set; }
    }
}
