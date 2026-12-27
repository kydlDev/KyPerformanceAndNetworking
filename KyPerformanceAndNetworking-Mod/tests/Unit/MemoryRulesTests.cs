// MemoryRulesTests.cs - unit tests: when memory is cleaned up (SAV-09, SAV-11, SAV-12).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Memory.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class MemoryRulesTests
{
    private const long Mb = 1L << 20;

    [TestCase(10d, false, 0d, 0d, 8000L, false)]
    [TestCase(10d, true, 0d, 0d, 8000L, true)]
    [TestCase(10d, false, 4d, 0d, 8000L, true)]
    [TestCase(10d, false, 0d, 61d, -1L, true)]
    [TestCase(10d, false, 0d, 0d, 300L, true)]
    [TestCase(10d, false, 0d, 0d, -1L, false)]
    [TestCase(10801d, false, 0d, 0d, 8000L, true)]
    public void Unload_WaitsForAGoodMoment(double waited, bool hidden, double menu, double empty, long free, bool runs)
    {
        Assert.That(UnloadRules.Runs(waited, hidden, menu, empty, free, false), Is.EqualTo(runs));
    }

    [TestCase(2d * 3600d, false, true)]
    [TestCase(2d * 3600d, true, false)]
    [TestCase(13d * 3600d, true, true)]
    public void Cleanup_AServerWaitsLonger(double waited, bool server, bool runs)
    {
        Assert.That(UnloadRules.Runs(waited, false, 0d, 0d, 9000, server), Is.EqualTo(runs));
    }

    [Test]
    public void Loading_CollectsWhenItIsBlack_AndLaterOnlyWhenThereIsMuch()
    {
        var timing = new GarbageTiming(500 * Mb);
        var steps = new List<GarbageStep>
        {
            timing.Next(true, false, false, 100 * Mb, false, 1d),
            timing.Next(true, false, false, 100 * Mb, false, 2d),
            timing.Next(true, false, false, 100 * Mb, false, 2.2d),
            timing.Next(true, false, false, 200 * Mb, false, 3d),
            timing.Next(true, false, false, 699 * Mb, false, 4d),
            timing.Next(true, false, false, 710 * Mb, false, 5d),
            timing.Next(true, false, false, 200 * Mb, false, 6d),
            timing.Next(true, true, false, 460 * Mb, false, 7d),
            timing.Next(true, true, false, 200 * Mb, false, 8d),
            timing.Next(false, false, false, 200 * Mb, false, 9d)
        };
        Assert.That(steps, Is.EqualTo(new[]
        {
            GarbageStep.Hold, GarbageStep.Hold, GarbageStep.Full, GarbageStep.Hold, GarbageStep.Hold, GarbageStep.Full,
            GarbageStep.Hold, GarbageStep.Full, GarbageStep.Usual, GarbageStep.Usual
        }));
    }

    [Test]
    public void Loading_WithLittleNewGarbage_TheScreenEndsWithoutAStop()
    {
        var timing = new GarbageTiming(500 * Mb);
        timing.Next(true, false, false, 100 * Mb, false, 1d);
        Assert.That(timing.Next(true, false, false, 100 * Mb, false, 3d), Is.EqualTo(GarbageStep.Full));
        Assert.That(timing.Next(true, false, false, 80 * Mb, false, 3.1d), Is.EqualTo(GarbageStep.Hold));
        Assert.That(timing.Next(true, true, false, 300 * Mb, false, 5d), Is.EqualTo(GarbageStep.Usual));
        Assert.That(timing.Next(false, false, false, 300 * Mb, false, 6d), Is.EqualTo(GarbageStep.Usual));
    }

    [Test]
    public void Loading_WithoutAWord_CollectsWhenTheScreenIsGone()
    {
        var timing = new GarbageTiming(500 * Mb);
        timing.Next(true, false, false, 100 * Mb, false, 1d);
        Assert.That(timing.Next(false, false, false, 100 * Mb, false, 2d), Is.EqualTo(GarbageStep.Full));
        Assert.That(timing.Next(false, false, false, 100 * Mb, false, 3d), Is.EqualTo(GarbageStep.Usual));
    }

    [TestCase(21d, 110L)]
    [TestCase(5d, 170L)]
    public void Fight_HoldsWithinLimits_ThenPaysInParts(double later, long usedMb)
    {
        var timing = new GarbageTiming(500 * Mb);
        Assert.That(timing.Next(false, false, true, 100 * Mb, false, 0d), Is.EqualTo(GarbageStep.Hold));
        Assert.That(timing.Next(false, false, true, 110 * Mb, false, 4d), Is.EqualTo(GarbageStep.Hold));
        Assert.That(timing.Next(false, false, true, usedMb * Mb, false, later), Is.EqualTo(GarbageStep.Part));
        Assert.That(timing.Next(false, false, true, usedMb * Mb, true, later + 1d), Is.EqualTo(GarbageStep.Part));
        Assert.That(timing.Next(false, false, true, usedMb * Mb, false, later + 2d), Is.EqualTo(GarbageStep.Usual));
        Assert.That(timing.Next(false, false, true, usedMb * Mb, false, later + 20d), Is.EqualTo(GarbageStep.Usual));
        Assert.That(timing.Next(false, false, true, usedMb * Mb, false, later + 33d), Is.EqualTo(GarbageStep.Hold));
    }

    [Test]
    public void Play_WaitsForTheLimit_ThenGoesInParts_AndWaitsAgain()
    {
        var timing = new GarbageTiming(500 * Mb, 300 * Mb);
        var steps = new List<GarbageStep>
        {
            timing.Next(false, false, false, 1000 * Mb, false, 0d),
            timing.Next(false, false, false, 1299 * Mb, false, 60d),
            timing.Next(false, false, true, 1299 * Mb, false, 61d),
            timing.Next(false, false, false, 1300 * Mb, false, 62d),
            timing.Next(false, false, false, 1300 * Mb, true, 63d),
            timing.Next(false, false, false, 1010 * Mb, false, 64d),
            timing.Next(false, false, false, 1012 * Mb, false, 65d),
            timing.Next(false, false, false, 1300 * Mb, false, 90d)
        };
        Assert.That(steps, Is.EqualTo(new[]
        {
            GarbageStep.Hold, GarbageStep.Hold, GarbageStep.Hold, GarbageStep.Part, GarbageStep.Part, GarbageStep.Usual,
            GarbageStep.Hold, GarbageStep.Hold
        }));
    }

    [Test]
    public void Play_UsesAQuietMomentEarly()
    {
        var timing = new GarbageTiming(500 * Mb, 300 * Mb);
        timing.Next(false, false, false, 1000 * Mb, false, 0d);
        Assert.That(timing.Next(false, false, false, 1063 * Mb, false, 1d, true), Is.EqualTo(GarbageStep.Hold));
        Assert.That(timing.Next(false, false, false, 1064 * Mb, false, 2d, true), Is.EqualTo(GarbageStep.Part));
    }

    [Test]
    public void Play_UnfinishedParts_AreLeftToTheGameForAWhile()
    {
        var timing = new GarbageTiming(500 * Mb, 300 * Mb);
        timing.Next(false, false, false, 1000 * Mb, false, 0d);
        timing.Next(false, false, false, 1300 * Mb, false, 1d);
        Assert.That(timing.Next(false, false, false, 1300 * Mb, true, 12d), Is.EqualTo(GarbageStep.Usual));
        Assert.That(timing.Next(false, false, false, 1300 * Mb, true, 20d), Is.EqualTo(GarbageStep.Usual));
        Assert.That(timing.Next(false, false, false, 1300 * Mb, false, 43d), Is.EqualTo(GarbageStep.Hold));
    }

    [Test]
    public void OldEntries_GoAfterHalfAnHour_AFewAtATime()
    {
        var list = Enumerable.Range(0, 700).ToDictionary(i => i, _ => 1L);
        var old = new OldEntries<int>();
        Assert.That(old.Forget(list, 0d), Is.Zero);
        list[900] = 5L; // younger
        list[3] = 9L; // deleted a second time
        Assert.That(old.Forget(list, 1799d), Is.Zero);
        Assert.That(old.Forget(list, 1800d), Is.EqualTo(499));
        Assert.That(old.Forget(list, 1801d), Is.EqualTo(200));
        Assert.That(list.Keys, Is.EquivalentTo(new[] { 3, 900 }));
    }
}
