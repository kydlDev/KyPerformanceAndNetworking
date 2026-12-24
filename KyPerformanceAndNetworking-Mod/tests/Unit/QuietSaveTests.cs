// QuietSaveTests.cs - unit tests: the map in the character file, the moment of a save, piles of items (SAV-04, SAV-05,
// SIM-19).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using KyPerformanceAndNetworking.Features.Saving.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class QuietSaveTests
{
    [TestCase(64)]
    [TestCase(100)]
    public void Map_IsOneBytePerPoint(int points)
    {
        var random = new Random(points);
        bool[] map = Enumerable.Range(0, points).Select(_ => random.Next(3) == 0).ToArray();
        int[] bits = new int[(points + 31) / 32];
        new BitArray(map).CopyTo(bits, 0);
        byte[] target = Enumerable.Repeat((byte)7, points + 8).ToArray();
        MapBits.Spread(bits, points, target, 4);
        Assert.That(target.Skip(4).Take(points), Is.EqualTo(map.Select(on => on ? (byte)1 : (byte)0)));
        Assert.That(target.Take(4).Concat(target.Skip(4 + points)), Is.All.EqualTo((byte)7));
    }

    [Test]
    public void Map_SameOnlyWithEveryPoint()
    {
        Assert.That(MapBits.Same(new[] { 1, 2 }, new[] { 1, 2 }), Is.True);
        Assert.That(MapBits.Same(new[] { 1, 2 }, new[] { 1, 3 }), Is.False);
        Assert.That(MapBits.Same(new[] { 1 }, new[] { 1, 0 }), Is.False);
    }

    [TestCase(5d, false, true, 0d, true)]
    [TestCase(5d, false, false, 3d, true)]
    [TestCase(5d, false, false, 1d, false)]
    [TestCase(5d, true, true, 9d, false)]
    [TestCase(181d, true, false, 0d, true)]
    public void Save_WaitsForACalmMoment(double waited, bool fight, bool busyHands, double still, bool saves)
    {
        Assert.That(CalmMoment.Saves(waited, fight, busyHands, still), Is.EqualTo(saves));
    }

    [TestCase(20, 30, 50, true)]
    [TestCase(20, 31, 50, false)]
    [TestCase(1, 1, 1, false)]
    public void Pile_NeverCutsAStack(int here, int there, int most, bool fits)
    {
        Assert.That(PileRules.Fits(here, there, most), Is.EqualTo(fits));
    }

    [Test]
    public void Pile_OnlyWithTheSameNotes()
    {
        var left = new Dictionary<string, string> { ["a"] = "1" };
        Assert.That(PileRules.SameNotes(left, new Dictionary<string, string> { ["a"] = "1" }), Is.True);
        Assert.That(PileRules.SameNotes(left, new Dictionary<string, string> { ["a"] = "2" }), Is.False);
        Assert.That(PileRules.SameNotes(left, new Dictionary<string, string> { ["b"] = "1" }), Is.False);
        Assert.That(PileRules.SameNotes(left, new Dictionary<string, string>()), Is.False);
    }
}
