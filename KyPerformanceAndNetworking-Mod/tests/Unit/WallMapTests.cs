// WallMapTests.cs - unit tests: a closed wall ends a look, and nothing else does (REN-05).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WallMapTests
{
    private static readonly ThingBox Chair = new(new Spot(0.3f, 1f, 10f), new Spot(0.5f, 0.5f, 0.5f));
    private static readonly Spot Eye = new(0.2f, 1.2f, 0.1f);
    private static readonly Spot There = new(0.3f, 1f, 10f);

    private static WallBox Wall(float x, float y, float z, double turn = 0d)
    {
        var right = new Spot((float)Math.Cos(turn), 0f, (float)-Math.Sin(turn));
        var forward = new Spot((float)Math.Sin(turn), 0f, (float)Math.Cos(turn));
        return new WallBox(new Spot(x, y, z), right, new Spot(0f, 1f, 0f), forward, new Spot(1f, 1f, 0.1f));
    }

    [Test]
    public void IsBlocked_ByAWallInBetween_UntilItIsGone()
    {
        var map = new WallMap();
        Assert.That(map.IsBlocked(Eye, There, Chair), Is.False);
        map.Add(7, Wall(0f, 1f, 5f));
        Assert.That(map.IsBlocked(Eye, There, Chair), Is.True);
        Assert.That(map.IsBlocked(There, Eye, new ThingBox(Eye, new Spot(0.1f, 0.1f, 0.1f))), Is.True);
        Assert.That(map.Remove(7), Is.True);
        Assert.That(map.Remove(7), Is.False);
        Assert.That(map.IsBlocked(Eye, There, Chair), Is.False);
    }

    [TestCase(3f, 1f, 5f, Description = "beside the way")]
    [TestCase(0f, 4f, 5f, Description = "above it")]
    [TestCase(0f, 1f, -3f, Description = "behind the camera")]
    [TestCase(0f, 1f, 12f, Description = "behind the thing")]
    [TestCase(0f, 1f, 9.7f, Description = "the thing hangs on it")]
    [TestCase(0f, 1f, 0.1f, Description = "the camera is in it")]
    public void IsBlocked_NotByWallsElsewhere(float x, float y, float z)
    {
        var map = new WallMap();
        map.Add(1, Wall(x, y, z));
        Assert.That(map.IsBlocked(Eye, There, Chair), Is.False);
    }

    [Test]
    public void IsBlocked_KnowsHowAWallIsTurned()
    {
        // along the way it is a thin line beside it, turned by a quarter it stands across
        var map = new WallMap();
        map.Add(1, Wall(0.9f, 1f, 5f, Math.PI / 2d));
        Assert.That(map.IsBlocked(Eye, There, Chair), Is.False);
        map.Add(2, Wall(0.9f, 1f, 5f, Math.PI / 4d));
        Assert.That(map.IsBlocked(Eye, There, Chair), Is.True);
    }

    // the squares repeat every 256 m; every direction and every quarter of the world has to work
    [TestCase(-1000f, 30f, 500f)]
    [TestCase(8000f, -5f, -9000f)]
    [TestCase(-0.5f, 0f, -0.5f)]
    public void IsBlocked_InEveryDirectionAndPlace(float x, float y, float z)
    {
        var map = new WallMap();
        map.Add(1, new WallBox(new Spot(x, y, z), new Spot(1f, 0f, 0f), new Spot(0f, 1f, 0f), new Spot(0f, 0f, 1f),
            new Spot(1f, 1f, 1f)));
        for (int turn = 0; turn < 24; turn++)
        {
            double angle = turn * Math.PI / 12d;
            float right = (float)Math.Cos(angle) * 20f;
            float front = (float)Math.Sin(angle) * 20f;
            var from = new Spot(x + right, y + 3f, z + front);
            var to = new Spot(x - right, y - 3f, z - front);
            var thing = new ThingBox(to, new Spot(0.3f, 0.3f, 0.3f));
            Assert.That(map.IsBlocked(from, to, thing), Is.True, $"turn {turn}");
            var above = new Spot(to.X, to.Y + 12f, to.Z);
            Assert.That(map.IsBlocked(from, above, new ThingBox(above, new Spot(0.3f, 0.3f, 0.3f))), Is.False,
                $"above, turn {turn}");
        }
    }

    [Test]
    public void HasChanged_HiddenAfterSomeLooksAndSeenAtOnce()
    {
        var map = new WallMap();
        for (int x = -4; x <= 4; x++)
        {
            for (int y = -2; y <= 4; y++)
            {
                map.Add(1, Wall(x * 2f, y * 2f, 5f));
            }
        }

        var thing = new WatchedThing { Box = Chair };
        for (int i = 1; i < HiddenRules.Looks; i++)
        {
            Assert.That(thing.HasChanged(map, Eye, Eye), Is.False);
        }

        Assert.That(thing.HasChanged(map, Eye, Eye), Is.True);
        Assert.That(thing.Hidden, Is.True);
        Assert.That(thing.HasChanged(map, Eye, Eye), Is.False);
        map.Remove(1);
        Assert.That(thing.HasChanged(map, Eye, Eye), Is.True);
        Assert.That(thing.Hidden, Is.False);
    }
}
