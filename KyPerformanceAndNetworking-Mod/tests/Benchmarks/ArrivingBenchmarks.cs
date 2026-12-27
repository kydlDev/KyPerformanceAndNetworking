// ArrivingBenchmarks.cs - BenchmarkDotNet benchmarks of what runs while a base of 117,600 objects comes up.

using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Benchmarks;

/// What runs while a base of 117,600 objects comes up, with everything still waiting: the most there is to do.
[MemoryDiagnoser]
public class ArrivingBenchmarks
{
    private const int Objects = 117600;
    private const int AtOnce = 500;
    private const int LooksPerFrame = 1000;
    private const int WearTurns = 2000;
    private const float Half = 200f;
    private const float High = 40f;

    private readonly WaitBook<int> _book = new();
    private readonly SettleNotes<int> _notes = new();
    private readonly ViewOrder _order = new();
    private readonly StirGrid _stirred = new();
    private readonly List<int> _taken = new();
    private (int East, int North)[] _cells;
    private float[] _distances;
    private int[] _kinds;
    private double _now;
    private (float East, float Up, float North)[] _places;

    [GlobalSetup]
    public void Setup()
    {
        RuleLog.Connect(_ => { }, () => false);
        var random = new Random(20261227);

        float Next(float most)
        {
            return ((float)random.NextDouble() * 2f - 1f) * most;
        }

        _places = Enumerable.Range(0, Objects).Select(_ => (Next(Half), Math.Abs(Next(High)), Next(Half))).ToArray();
        _cells = _places.Select(at => ViewOrder.CellOf(at.East, at.North, false)).ToArray();
        _distances = _places.Select(at => at.East * at.East + at.North * at.North).ToArray();
        _kinds = Enumerable.Range(0, Objects).Select(i => i % 10 == 0 ? 0 : 2).ToArray();
        for (int i = 0; i < Objects; i++)
        {
            _book.Put(_kinds[i], _cells[i], i);
            _notes.Note(i, 1f, 0d);
            if (i % 10 == 0)
            {
                _stirred.Added(_places[i].East, _places[i].Up, _places[i].North, 2f);
            }
        }
    }

    // Runs: every frame. The next 500 objects of all that wait; they go back in for the next time
    [Benchmark]
    public int Waiting_TheNextOnes()
    {
        _now += 0.1d;
        _order.Look((8f, 8f), false, (0f, 1f), _now);
        _taken.Clear();
        int count = _book.Take(AtOnce, _order, (one, other) => _distances[one].CompareTo(_distances[other]), _taken);
        foreach (int one in _taken)
        {
            _book.Put(_kinds[one], _cells[one], one);
        }

        return count;
    }

    // Runs: every frame behind a loading screen. How near is the first thing that is missing?
    [Benchmark]
    public int Waiting_FirstRing()
    {
        return _book.FirstRing(_order);
    }

    // Runs: every frame. A thousand pieces whose support has not settled yet
    [Benchmark]
    public int Support_OneFrame()
    {
        return _notes.Round(LooksPerFrame, 1d, (_, _) => { });
    }

    // Runs: every frame. Did something change near these 2,000 pieces?
    [Benchmark]
    public int Stirred_OneFrame()
    {
        int sum = 0;
        for (int i = 0; i < WearTurns; i++)
        {
            sum += _stirred.NumberAt(_places[i].East, _places[i].Up, _places[i].North);
        }

        return sum;
    }

    // Runs: loaded object. The support of one piece changed, and its neighbours are told
    [Benchmark]
    public int Stirred_OnePiece()
    {
        (float east, float up, float north) = _places[0];
        _stirred.Added(east, up, north, 2f);
        return _stirred.NumberAt(east, up, north);
    }
}
