// RiverSearchTests.cs - unit tests: lakes and streams are found as if one try came after the other (STR-20).

using System;
using System.Collections.Generic;
using System.Linq;
using FsCheck;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Tests.Common;
using Random = System.Random;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RiverSearchTests
{
    private static float Metres(float east, float north, float otherEast, float otherNorth)
    {
        float x = east - otherEast;
        float y = north - otherNorth;
        return (float)Math.Sqrt(x * x + y * y);
    }

    // the plain way: every pair, the first of the nearest ones
    private static List<(float, float)> Plain(List<(float X, float Y)> points, float range)
    {
        var left = new List<(float X, float Y)>();
        while (points.Count > 0)
        {
            (float X, float Y) at = points[0];
            points.RemoveAt(0);
            int near = Near(points, at, range);
            while (near >= 0)
            {
                at = ((at.X + points[near].X) * 0.5f, (at.Y + points[near].Y) * 0.5f);
                points[near] = points[points.Count - 1];
                points.RemoveAt(points.Count - 1);
                near = Near(points, at, range);
            }

            left.Add(at);
        }

        return left;
    }

    private static int Near(List<(float X, float Y)> points, (float X, float Y) at, float range)
    {
        int near = -1;
        float best = 99999f;
        for (int i = 0; i < points.Count; i++)
        {
            float metres = Metres(at.X, at.Y, points[i].X, points[i].Y);
            if (metres > 0f && metres < range && metres < best)
            {
                near = i;
                best = metres;
            }
        }

        return near;
    }

    private static List<(float, float)> Ours(List<(float X, float Y)> points, float range)
    {
        return PointMerge.Merge(points.Select(one => one.X).ToArray(), points.Select(one => one.Y).ToArray(), range,
            Metres);
    }

    [Test]
    public void Merge_GivesTheSamePointsInTheSameOrder_AsEveryPair()
    {
        // on a grid as the game asks for: many pairs are equally far apart
        Gen<(float, float)> point = from x in Gen.Choose(-12, 12)
                                    from y in Gen.Choose(-12, 12)
                                    select (x * 128f, y * 128f);
        Props.Check(Prop.ForAll(Gen.ListOf(point).ToArbitrary(), points =>
        {
            var grid = points.Distinct().ToList();
            return Ours(grid, 800f).SequenceEqual(Plain(grid.ToList(), 800f)) &&
                   Ours(grid, 200f).SequenceEqual(Plain(grid.ToList(), 200f));
        }));
    }

    [Test]
    public void Merge_PointsAnywhere_GivesTheSame()
    {
        Gen<(float, float)> point = from x in Props.GameFloat(1500f)
                                    from y in Props.GameFloat(1500f)
                                    select (x, y);
        Props.Check(Prop.ForAll(Gen.ListOf(point).ToArbitrary(),
            points => Ours(points.Distinct().ToList(), 400f)
                .SequenceEqual(Plain(points.Distinct().ToList(), 400f))));
    }

    [Test]
    public void Merge_ExactlyInRange_StaysApart()
    {
        Assert.That(Ours(new List<(float, float)> { (0f, 0f), (800f, 0f) }, 800f), Has.Count.EqualTo(2));
        Assert.That(Ours(new List<(float, float)> { (0f, 0f), (799f, 0f) }, 800f), Is.EqualTo(new[] { (399.5f, 0f) }));
        Assert.That(Ours(new List<(float, float)>(), 800f), Is.Empty);
    }

    [Test]
    public void Merge_TheSamePointTwice_StaysTwice()
    {
        // as in the game: a point is never its own neighbour
        Assert.That(Ours(new List<(float, float)> { (5f, 5f), (5f, 5f) }, 800f),
            Is.EqualTo(new[] { (5f, 5f), (5f, 5f) }));
    }

    [Test]
    public void Find_TheFirstThatFits_AndTheDiceStandAfterIt()
    {
        Gen<(int Seed, int Tries, int Batch, int Fits)> any = from seed in Gen.Choose(1, 100000)
                                                              from tries in Gen.Choose(0, 120)
                                                              from batch in Gen.Choose(1, 40)
                                                              from fits in Gen.Choose(0, 100)
                                                              select (seed, tries, batch, fits);
        Props.Check(Prop.ForAll(any.ToArbitrary(), one =>
        {
            var random = new Random(one.Seed);
            int[] dice = Enumerable.Range(0, 200).Select(_ => random.Next(100)).ToArray();
            int first = Enumerable.Range(0, one.Tries).Where(i => dice[i] < one.Fits).DefaultIfEmpty(-1).First();
            int thrown = 0;
            int began = 0;
            int hit = FirstHit.Find(one.Tries, one.Batch, count =>
            {
                began = thrown;
                thrown += count;
            }, i => dice[began + i] < one.Fits, used => thrown = began + used);
            return hit < 0
                ? first < 0 && thrown == one.Tries
                : began + hit == first && thrown == first + 1;
        }));
    }

    [Test]
    public void Find_NothingIsCalculatedAfterAHit()
    {
        var batches = new List<int>();
        int hit = FirstHit.Find(100, 32, batches.Add, i => batches.Count == 2 && i == 3, _ => { });
        Assert.That(hit, Is.EqualTo(3));
        Assert.That(batches, Is.EqualTo(new[] { 32, 32 }));
        batches.Clear();
        Assert.That(FirstHit.Find(100, 32, batches.Add, _ => false, _ => { }), Is.EqualTo(-1));
        Assert.That(batches, Is.EqualTo(new[] { 32, 32, 32, 4 }));
    }
}
