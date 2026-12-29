// NewPartsBenchmarks.cs - BenchmarkDotNet benchmarks of the rules that came in on 2026-12-28.

using System.Linq;
using BenchmarkDotNet.Attributes;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.LogLines.Domain;

namespace KyPerformanceAndNetworking.Tests.Benchmarks;

/// Rules for equal sounds, crowded smoke, repeated log lines and simple shadows, each in the amount of a scene with a
/// thousand fires. What they cost must be far below what they save.
[MemoryDiagnoser]
public class NewPartsBenchmarks
{
    private const int Many = 1000;

    private const string Fault = "NullReferenceException: Object reference not set to an instance of an " +
                                 "object\nStack trace:\nSomeMod.Thing.Update () (at " +
                                 "<0123456789abcdef>:0)\nUnityEngine.Component.SendMessage () (at " +
                                 "<fedcba9876543210>:0)";

    private readonly bool[] _casts = { true, true, false, true };
    private object[] _lines;
    private string[] _texts;
    private RepeatedLines _written;

    [GlobalSetup]
    public void Setup()
    {
        RuleLog.Connect(_ => { }, () => false);
        _lines = Enumerable.Range(0, Many).Select(_ => new object()).ToArray();
        _texts = Enumerable.Range(0, Many).Select(i => $"{i}. {Fault}").ToArray();
        _written = new RepeatedLines();
    }

    // Runs: every frame (its budget; in truth twice a second). A thousand sounds that go on and on
    [Benchmark]
    public int Sounds_OneRound()
    {
        int rest = 0;
        for (int i = 0; i < Many; i++)
        {
            rest += HearingRules.IsOneTooMany(i, i % 2 == 0) || HearingRules.IsSilenced(i % 3 == 0, 0f) ? 1 : 0;
        }

        return rest;
    }

    // Runs: every frame (its budget; in truth twice a second). The smoke of a thousand fires
    [Benchmark]
    public int Smoke_OneRound()
    {
        int fade = 0;
        for (int i = 0; i < Many; i++)
        {
            fade += SmokeLimit.MayMakeOne(i % 250) && SmokeLimit.IsCrowded(100f, 99f + i % 3) ? 1 : 0;
        }

        return fade;
    }

    // Runs: every frame (its budget; in truth for each warning and error). A thousand times the same fault: the
    // file and the console ask about the same line
    [Benchmark]
    public int Log_AThousandTimesTheSameFault()
    {
        int written = 0;
        for (int i = 0; i < Many; i++)
        {
            written += _written.IsNew(_lines[i], "Unity Log", "Error", _texts[i]) ? 1 : 0;
            written += _written.IsNew(_lines[i], "Unity Log", "Error", _texts[i]) ? 1 : 0;
        }

        return written;
    }

    // Runs: every frame (its budget; in truth once while a block is joined). A block of a thousand pieces
    [Benchmark]
    public int Shadows_AThousandPieces()
    {
        int sum = 0;
        for (int i = 0; i < Many; i++)
        {
            sum += ShadowStepRules.Of(i % 3, _casts);
        }

        return sum;
    }
}
