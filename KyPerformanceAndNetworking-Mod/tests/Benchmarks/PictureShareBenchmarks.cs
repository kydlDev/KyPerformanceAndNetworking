// PictureShareBenchmarks.cs - BenchmarkDotNet benchmark of the look at far things (BIO-02, BIO-03).

using System;
using BenchmarkDotNet.Attributes;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Benchmarks;

/// One round of the far picture: 300 objects in every frame, the most the walk looks at. It may cost a few
/// microseconds.
[MemoryDiagnoser]
public class PictureShareBenchmarks
{
    private const int PerFrame = 300;
    private const float Tangent = 0.63f;

    private readonly float[] _distances = new float[PerFrame];
    private readonly bool[] _gone = new bool[PerFrame];
    private readonly float[] _sizes = new float[PerFrame];

    [GlobalSetup]
    public void Setup()
    {
        var random = new Random(20261224);
        for (int i = 0; i < PerFrame; i++)
        {
            _sizes[i] = (float)random.NextDouble() * 8f;
            _distances[i] = (float)random.NextDouble() * 500f;
            _gone[i] = random.Next(2) == 0;
        }
    }

    // Runs: every frame
    [Benchmark]
    public int OneFrame()
    {
        int left = 0;
        for (int i = 0; i < PerFrame; i++)
        {
            float share = PictureShare.Of(_sizes[i], _distances[i], Tangent);
            left += PictureShare.MayGo(_gone[i], share, PictureShare.Tiny) ? 1 : 0;
        }

        return left;
    }
}
