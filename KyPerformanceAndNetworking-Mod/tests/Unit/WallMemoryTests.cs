// WallMemoryTests.cs - unit tests: the wall that ended the last look is asked first and changes no answer (REN-05).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>A look that remembers nothing.</summary>
internal static class FreshLook
{
    internal static bool IsBlocked(this WallMap map, in Spot from, in Spot to, in ThingBox thing)
    {
        int wall = 0;
        return map.IsBlocked(from, to, thing, ref wall);
    }
}

public class WallMemoryTests
{
    private const float Town = 60f;
    private const int Walls = 800;

    [Test]
    public void AThousandLooks_GiveTheSameAnswer_WithAndWithoutMemory()
    {
        var random = new Random(20261229);
        var map = new WallMap();
        for (int i = 0; i < Walls; i++)
        {
            map.Add(i, Wall(Any(random), i % 2 == 0));
        }

        int wall = 0, blocked = 0;
        for (int i = 0; i < 1000; i++)
        {
            // now and then a wall goes, and another one takes its number in the map
            if (i % 10 == 0)
            {
                map.Remove(i / 10);
                map.Add(Walls + i, Wall(Any(random), i % 20 == 0));
            }

            Spot from = Any(random), to = Any(random);
            var thing = new ThingBox(to, new Spot(0.3f, 0.3f, 0.3f));
            bool fresh = map.IsBlocked(from, to, thing);
            Assert.That(map.IsBlocked(from, to, thing, ref wall), Is.EqualTo(fresh), $"look {i}");
            Assert.That(map.IsBlocked(from, to, thing, ref wall), Is.EqualTo(fresh), $"look {i}, once more");
            blocked += fresh ? 1 : 0;
        }

        Assert.That(blocked, Is.InRange(100, 990), "both answers have to come");
    }

    [Test]
    public void AWallThatIsGone_EndsNothing()
    {
        var map = new WallMap();
        map.Add(1, Wall(new Spot(10f, 1f, 1f), false));
        map.Add(2, Wall(new Spot(1f, 1f, 40f), false));
        var from = new Spot(10f, 1f, -8f);
        var to = new Spot(10f, 1f, 12f);
        var thing = new ThingBox(to, new Spot(0.1f, 0.1f, 0.1f));
        int wall = 1;
        Assert.That(map.IsBlocked(from, to, thing, ref wall), Is.True);
        Assert.That(wall, Is.Zero, "the number of the wall in the way");
        map.Remove(1);
        Assert.That(map.IsBlocked(from, to, thing, ref wall), Is.False);
    }

    private static Spot Any(Random random)
    {
        return new Spot((float)random.NextDouble() * Town, (float)random.NextDouble() * 12f,
            (float)random.NextDouble() * Town);
    }

    private static WallBox Wall(Spot middle, bool turned)
    {
        var east = new Spot(1f, 0f, 0f);
        var north = new Spot(0f, 0f, 1f);
        return new WallBox(middle, turned ? north : east, new Spot(0f, 1f, 0f), turned ? east : north,
            new Spot(1f, 1f, 0.1f));
    }
}
