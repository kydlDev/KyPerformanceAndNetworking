// DrawingEdgesTests.cs - unit tests: the edges of the rules for drawing and for the far land.

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.FarView.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: the edges of the rules for drawing and for the far land.</summary>
[TestFixture]
internal sealed class DrawingEdgesTests
{
    private static readonly int[] Signs = { -1, 0, 1 };

    private static readonly (float X, float Y, float Z)[] Ways =
        Signs.SelectMany(x => Signs.SelectMany(y => Signs.Select(z => ((float)x, (float)y, (float)z)))).ToArray();

    // two triangles; their first corners are at the same place and look into two directions
    private static int[] TwoCorners((float X, float Y, float Z) one, (float X, float Y, float Z) other)
    {
        float[] points = { 0f, 0f, 0f, 10f, 0f, 0f, 0f, 10f, 0f, 0f, 0f, 0f };
        float[] ups = { one.X, one.Y, one.Z, 0f, 1f, 0f, 0f, 1f, 0f, other.X, other.Y, other.Z };
        return SimplerModel.Of(points, ups, new[] { 0, 1, 2, 3, 1, 2 }, 1f);
    }

    [Test]
    public void SimplerModel_CornersBecomeOne_OnlyWhenTheyLookTheSameWay()
    {
        using (Assert.EnterMultipleScope())
        {
            foreach ((float X, float Y, float Z) one in Ways)
            {
                foreach ((float X, float Y, float Z) other in Ways)
                {
                    int second = one == other ? 0 : 3;
                    Assert.That(TwoCorners(one, other), Is.EqualTo(new[] { 0, 1, 2, second, 1, 2 }), $"{one} {other}");
                }
            }
        }
    }

    [TestCase(0.5f, 0)]
    [TestCase(-0.5f, 0)]
    [TestCase(0.6f, 3)]
    [TestCase(-0.6f, 3)]
    public void SimplerModel_AlmostStraight_IsStraight(float side, int second)
    {
        Assert.That(TwoCorners((0f, 0f, 0f), (side, 0f, 0f))[3], Is.EqualTo(second));
    }

    [Test]
    public void SimplerModel_CornersThatAreNoTriangle_AreLeftOut()
    {
        float[] points = { 0f, 0f, 0f, 10f, 0f, 0f, 0f, 10f, 0f };
        Assert.That(SimplerModel.Of(points, Array.Empty<float>(), new[] { 0, 1, 2, 0, 1 }, 1f),
            Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void SolidRules_APictureWithoutAWholePoint_IsFull()
    {
        Assert.That(SolidRules.Lowest(new byte[] { 1, 2, 3 }), Is.EqualTo(byte.MaxValue));
        Assert.That(SolidRules.Lowest(new byte[] { 1, 2, 3, 9 }), Is.EqualTo(9));
    }

    [Test]
    public void WaterKind_NamesEveryDepthExactly()
    {
        float depth = 0.12345679f;
        float next = BitConverter.ToSingle(
            BitConverter.GetBytes(BitConverter.ToInt32(BitConverter.GetBytes(depth), 0) + 1),
            0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(WaterKind.Of("lake", new[] { 1.5f, 2f }, true), Is.EqualTo("lake|True|1.5|2"));
            Assert.That(WaterKind.Of("lake", new[] { depth }, true),
                Is.Not.EqualTo(WaterKind.Of("lake", new[] { next }, true)));
        }
    }

    [Test]
    public void CrashSigns_AlsoAtTheBeginningOfALine()
    {
        Assert.That(CrashSigns.DriverFailed(true, new[] { "device removed" }), Is.True);
    }

    [TestCase(10, 10, 64)]
    [TestCase(10, 65, 128)]
    [TestCase(256, 10, 256)]
    [TestCase(256, 300, 512)]
    [TestCase(1024, 1500, 1500)]
    public void GrassRoom_NeverGetsSmaller(int now, int wanted, int room)
    {
        Assert.That(GrassRoom.For(now, wanted), Is.EqualTo(room));
    }

    [Test]
    public void WallMap_WallsThatAreGone_LeaveTheirRoom()
    {
        var map = new WallMap();
        (int, int) before = map.Room;
        var wall = new WallBox(new Spot(0f, 1f, 5f), new Spot(1f, 0f, 0f), new Spot(0f, 1f, 0f), new Spot(0f, 0f, 1f),
            new Spot(1f, 1f, 0.1f));
        for (int i = 0; i < 5000; i++)
        {
            map.Add(i, wall);
            map.Add(-i - 1, wall);
            map.Remove(i);
            map.Remove(-i - 1);
        }

        Assert.That(map.Room, Is.EqualTo(before));
    }

    [Test]
    public void WallMap_AWallBesideTheWay_IsNotRemembered()
    {
        var map = new WallMap();
        map.Add(1, new WallBox(new Spot(0.9f, 1f, 5f), new Spot(0f, 0f, -1f), new Spot(0f, 1f, 0f),
            new Spot(1f, 0f, 0f), new Spot(1f, 1f, 0.1f)));
        int wall = 3;
        var there = new Spot(0.3f, 1f, 10f);
        bool blocked = map.IsBlocked(new Spot(0.2f, 1.2f, 0.1f), there, new ThingBox(there, new Spot(0.5f, 0.5f, 0.5f)),
            ref wall);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(blocked, Is.False);
            Assert.That(wall, Is.EqualTo(3));
        }
    }

    [Test]
    public void ChangeRules_AskOnlyThePointsOfTheTile()
    {
        // 5 x 5 points, 16 m apart; the two columns in the east are one metre higher
        float[] changes = Enumerable.Range(0, 25).Select(i => i % 5 >= 3 ? 1f : 0f).ToArray();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ChangeRules.Around(changes, 16f, 0f, 1f), Is.EqualTo(1f));
            Assert.That(ChangeRules.Around(changes, 0f, 0f, 1f), Is.EqualTo(0f));
            Assert.That(ChangeRules.Around(changes, 32f, 0f, 40f), Is.EqualTo(1f));
            Assert.That(ChangeRules.Around(changes, 32f, 32f, 40f), Is.EqualTo(1f));
            Assert.That(ChangeRules.Around(changes, 0f, 16f, 40f), Is.EqualTo(1f / 3f).Within(0.0001f));
        }
    }

    [Test]
    public void FarRings_AreRound_AndTheNearestComeFirst()
    {
        List<(int X, int Y)> zones = FarRings.Around(10, 20, 1, 3);
        IEnumerable<(int, int)> wanted = Enumerable.Range(0, 60 * 60).Select(i => (X: i % 60, Y: i / 60))
            .Where(one => Away(one) <= 9 && Away(one) > 2).Select(one => (one.X, one.Y));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(zones, Is.EquivalentTo(wanted));
            Assert.That(zones, Does.Contain((13, 20)).And.Contain((7, 20)).And.Contain((10, 23)).And.Contain((10, 17)));
            Assert.That(zones.Select(Away), Is.Ordered);
        }

        int Away((int X, int Y) one)
        {
            return (one.X - 10) * (one.X - 10) + (one.Y - 20) * (one.Y - 20);
        }
    }

    [TestCase(0, 1d, false)]
    [TestCase(1, 9.9d, true)]
    [TestCase(1, 10d, false)]
    public void FarRings_StayWhileSomethingIsMissing_ButNotForever(int missing, double seconds, bool stays)
    {
        Assert.That(FarRings.Stays(missing, seconds), Is.EqualTo(stays));
    }

    [TestCase(100f, 60f, true)]
    [TestCase(100.1f, 60f, false)]
    [TestCase(0f, 60f, true)]
    [TestCase(50f, 50f, true)]
    [TestCase(50f, 49.9f, false)]
    [TestCase(50f, 200f, true)]
    [TestCase(50f, 200.1f, false)]
    public void TreeRule_ItsLimitsBelongToIt(float altitude, float fromMiddle, bool allowed)
    {
        var rule = new TreeRule(0f, 100f, 0f, 30f, 50f, 200f);
        Assert.That(rule.Allows(new TreeGround(altitude, 0.95f, fromMiddle)), Is.EqualTo(allowed));
    }
}
