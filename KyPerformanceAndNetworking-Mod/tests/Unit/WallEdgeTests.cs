// WallEdgeTests.cs - unit tests: boxes, walls and what is behind them, with numbers that can be checked by hand
// (REN-05).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WallEdgeTests
{
    [Test]
    public void Spot_Dot_TakesAllThreeNumbers()
    {
        Assert.That(new Spot(1f, 2f, 3f).Dot(new Spot(4f, 5f, 6f)), Is.EqualTo(32f));
    }

    [Test]
    public void ThingBox_PlacesAndDistances()
    {
        var box = new ThingBox(new Spot(10f, 20f, 30f), new Spot(1f, 2f, 3f));
        Assert.That(box.At((1f, 1f, 1f)), Is.EqualTo(new Spot(11f, 22f, 33f)));
        Assert.That(box.Distance(new Spot(14f, 20f, 30f)), Is.EqualTo(3f));
        Assert.That(box.Distance(new Spot(10f, 27f, 30f)), Is.EqualTo(5f));
        Assert.That(box.Distance(new Spot(10f, 20f, 38f)), Is.EqualTo(5f));
        Assert.That(box.Distance(new Spot(14f, 26f, 30f)), Is.EqualTo(5f));
        Assert.That(box.Distance(new Spot(10.5f, 21f, 28f)), Is.Zero);
    }

    [Test]
    public void WallBox_Reach_OfATurnedWall()
    {
        var wall = new WallBox(new Spot(0f, 0f, 0f), new Spot(0.5f, -1f, 2f), new Spot(-2f, 0.5f, 1f),
            new Spot(1f, 2f, -0.5f), new Spot(2f, 3f, 5f));
        Assert.That(wall.Reach(), Is.EqualTo(new Spot(12f, 13.5f, 9.5f)));
    }

    [Test]
    public void WallBox_Entry_OrMissed()
    {
        var from = new Spot(0f, 0f, 0f);
        var way = new Spot(20f, 0f, 0f);
        Assert.That(Wall(10f, 0f, 0f, 1f, 1f, 1f).Entry(from, way), Is.EqualTo(0.45f).Within(0.0001f));
        Assert.That(Wall(10f, 5f, 0f, 1f, 1f, 1f).Entry(from, way), Is.EqualTo(WallBox.Missed));
        Assert.That(Wall(10f, 0f, 5f, 1f, 1f, 1f).Entry(from, way), Is.EqualTo(WallBox.Missed));
        Assert.That(Wall(10f, 1f, 0f, 1f, 1f, 1f).Entry(from, way), Is.EqualTo(0.45f).Within(0.0001f));
        Assert.That(Wall(0f, 0f, 0f, 1f, 1f, 1f).Entry(from, way), Is.EqualTo(WallBox.Missed));
    }

    [Test]
    public void Map_TheWallOfTheThingItself_DoesNotHideIt()
    {
        var map = new WallMap();
        map.Add(1, Wall(13f, 9f, 10f, 0.5f, 10f, 10f));
        var from = new Spot(3f, 4f, 5f);
        var to = new Spot(23f, 14f, 15f);

        // the way meets the wall at 12.5, 8.75, 9.75
        var itself = new ThingBox(new Spot(12.5f, 8.75f, 9.75f), new Spot(0.1f, 0.1f, 0.1f));
        var other = new ThingBox(to, new Spot(0.1f, 0.1f, 0.1f));
        Assert.That(map.IsBlocked(from, to, itself), Is.False);
        Assert.That(map.IsBlocked(from, to, other), Is.True);
    }

    [Test]
    public void Map_WhatTouchesTheThing_DoesNotHideIt()
    {
        var map = new WallMap();
        map.Add(1, Wall(20.6f, 1f, 1f, 1f, 1f, 1f));
        var thing = new ThingBox(new Spot(30f, 1f, 1f), new Spot(0.1f, 0.1f, 0.1f));
        Assert.That(map.IsBlocked(new Spot(0f, 1f, 1f), new Spot(20f, 1f, 1f), thing), Is.False);
        Assert.That(map.IsBlocked(new Spot(0f, 1f, 1f), new Spot(24f, 1f, 1f), thing), Is.True);
    }

    [Test]
    public void Map_Remove_TakesTheRightOneOfTwoInTheSamePlace()
    {
        var map = new WallMap();
        map.Add(1, Wall(10f, 1f, 1f, 0.2f, 0.9f, 0.9f));
        map.Add(2, Wall(10f, 1f, 1f, 0.2f, 0.9f, 0.9f));
        var from = new Spot(0f, 1f, 1f);
        var to = new Spot(20f, 1f, 1f);
        var thing = new ThingBox(to, new Spot(0.1f, 0.1f, 0.1f));
        Assert.That(map.Remove(1), Is.True);
        Assert.That(map.IsBlocked(from, to, thing), Is.True);
        Assert.That(map.Remove(2), Is.True);
        Assert.That(map.IsBlocked(from, to, thing), Is.False);
        Assert.That(map.Remove(2), Is.False);
    }

    [Test]
    public void Map_GrowsWithTheBase_AndKeepsEveryWall()
    {
        const int walls = 1100;
        var map = new WallMap();
        for (int i = 0; i < walls; i++)
        {
            map.Add(i, Wall(i % 100 * 2f + 1f, 21f, i / 100 * 10f + 1f, 0.9f, 2.5f, 2.5f));
        }

        Assert.That(map.Pieces, Is.EqualTo(walls));
        for (int i = 0; i < walls; i++)
        {
            float x = i % 100 * 2f + 1f;
            float z = i / 100 * 10f + 1f;
            var to = new Spot(x, 11f, z);
            var thing = new ThingBox(to, new Spot(0.1f, 0.1f, 0.1f));
            Assert.That(map.IsBlocked(new Spot(x, 31f, z), to, thing), Is.True, $"wall {i}");
        }
    }

    [Test]
    public void Watched_TheSecondPlace_HelpsToSee()
    {
        // the eye sees nothing, but from where the player is soon it is free
        var walls = new WallMap();
        walls.Add(1, Wall(10f, 0f, 0f, 0.5f, 5f, 5f));
        var thing = new WatchedThing { Box = new ThingBox(new Spot(20f, 0f, 0f), new Spot(2f, 2f, 2f)) };
        for (int look = 0; look < HiddenRules.Places; look++)
        {
            Assert.That(thing.HasChanged(walls, new Spot(0f, 0f, 0f), new Spot(20f, 0f, 40f)), Is.False);
        }

        Assert.That(thing.Hidden, Is.False);
    }

    /// The eye sees only the corner that is up and to the left; the player's next place sees nothing. That corner is
    /// one of the places of the first three looks, and the next three look at others.
    [Test]
    public void Watched_LooksAtOtherPlacesEachTime()
    {
        var walls = new WallMap();
        walls.Add(1, Wall(10f, -2.3f, 0f, 0.5f, 2.7f, 5f));
        walls.Add(2, Wall(10f, 0f, 2.3f, 0.5f, 5f, 2.7f));
        walls.Add(3, Wall(20f, 0f, 20f, 8f, 8f, 0.5f));
        var thing = new WatchedThing { Box = new ThingBox(new Spot(20f, 0f, 0f), new Spot(2f, 2f, 2f)) };
        for (int look = 1; look <= 5; look++)
        {
            Assert.That(thing.HasChanged(walls, new Spot(0f, 0f, 0f), new Spot(20f, 0f, 40f)), Is.False, $"{look}");
        }

        Assert.That(thing.HasChanged(walls, new Spot(0f, 0f, 0f), new Spot(20f, 0f, 40f)), Is.True);
        Assert.That(thing.Hidden, Is.True);
    }

    private static WallBox Wall(float x, float y, float z, float halfX, float halfY, float halfZ)
    {
        return new WallBox(new Spot(x, y, z), new Spot(1f, 0f, 0f), new Spot(0f, 1f, 0f), new Spot(0f, 0f, 1f),
            new Spot(halfX, halfY, halfZ));
    }
}
