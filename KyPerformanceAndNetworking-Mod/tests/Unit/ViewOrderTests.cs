// ViewOrderTests.cs - unit tests: around the player first, then what he looks at, then the rest (STR-30).

using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ViewOrderTests
{
    private const int Animal = 0;
    private const int Solid = 2;

    private ViewOrder _order;

    [SetUp]
    public void SetUp()
    {
        // in the middle of cell 0, 0 and looking north
        _order = new ViewOrder();
        _order.Look((8f, 8f), false, (0f, 1f), 1d);
    }

    [TearDown]
    public void TearDown()
    {
        ViewOrder.On = true;
    }

    [Test]
    public void AroundThePlayer_AllDirectionsAreEqual()
    {
        Assert.That(_order.Rank(Solid, (0, -4)), Is.EqualTo(_order.Rank(Solid, (0, 4))));
        Assert.That(_order.Rank(Solid, (0, -5)), Is.GreaterThan(_order.Rank(Solid, (0, 6))));
    }

    [Test]
    public void FartherAway_WhatHeLooksAtComesFirst_AndTheRestIsNotForgotten()
    {
        Assert.That(_order.Rank(Solid, (0, 10)), Is.GreaterThan(_order.Rank(Solid, (0, -8))));
        Assert.That(_order.Rank(Solid, (0, -8)), Is.GreaterThan(_order.Rank(Solid, (0, 20))));
    }

    [Test]
    public void AnAnimalNearby_ComesBeforeFartherWalls_ButAfterEveryFloorItCanStandOn()
    {
        Assert.That(_order.Rank(Animal, (3, 0)), Is.LessThan(_order.Rank(Solid, (0, 3))));
        _order.Hurry((50f, 14f), false);
        Assert.That(_order.Rank(Animal, (3, 0)), Is.GreaterThan(_order.Rank(Solid, (0, 3))));
        foreach (int east in Enumerable.Range(2, 3))
        {
            foreach (int north in Enumerable.Range(-1, 3))
            {
                Assert.That(_order.Rank(Solid, (east, north)), Is.GreaterThan(_order.Rank(Animal, (3, 0))));
            }
        }

        Assert.That(_order.Rank(Solid, (5, 0)), Is.LessThan(_order.Rank(Animal, (3, 0))), "too far to stand on");
        _order.Hurry((8f, 328f), false);
        Assert.That(_order.Rank(Solid, (0, 20)), Is.LessThan(_order.Rank(Solid, (0, 6))), "far away it waits");
        _order.Calm();
        Assert.That(_order.Rank(Animal, (3, 0)), Is.LessThan(_order.Rank(Solid, (0, 3))));
    }

    [Test]
    public void AfterALoadingScreen_ThePictureComesFirst_ButNeverBeforeWhatIsRightAroundHim()
    {
        _order.EqualRings = ViewOrder.AroundRingsAfterArrival;
        Assert.That(_order.Rank(Solid, (0, 6)), Is.GreaterThan(_order.Rank(Solid, (0, -4))));
        Assert.That(_order.Rank(Solid, (0, -2)), Is.GreaterThan(_order.Rank(Solid, (0, 4))));
        Assert.That(_order.Rank(Solid, (0, -4)), Is.GreaterThan(_order.Rank(Solid, (0, 12))), "not forgotten");
    }

    [Test]
    public void WithoutAPicture_AllDirectionsAreEqual()
    {
        _order.Look((8f, 8f), false, (0f, 0f), 2d);
        Assert.That(_order.Rank(Solid, (0, -9)), Is.EqualTo(_order.Rank(Solid, (0, 9))));
        ViewOrder.On = false;
        _order.Look((8f, 8f), false, (0f, 1f), 3d);
        Assert.That(_order.Rank(Solid, (0, -9)), Is.EqualTo(_order.Rank(Solid, (0, 9))));
    }

    [Test]
    public void WhereHeRunsTo_IsNearAlready()
    {
        Assert.That(_order.Ring((0, -3)), Is.EqualTo(2));
        _order.Look((8f, 1f), false, (0f, 1f), 2d);
        _order.Look((8f, -7f), false, (0f, 1f), 3d);
        Assert.That(_order.Ring((0, -3)), Is.Zero, "eight metres a second to the south, two seconds ahead");
        _order.Look((8f, 5000f), false, (0f, 1f), 4d);
        Assert.That(_order.Ring((0, 700)), Is.GreaterThan(300), "a teleport is no running");
    }

    [Test]
    public void NothingStandsThere_BeforeAnyFloorBesideIt()
    {
        foreach (int east in Enumerable.Range(-14, 29))
        {
            foreach (int north in Enumerable.Range(-14, 29))
            {
                int animal = _order.Rank(Animal, (east, north));
                foreach (int x in Enumerable.Range(-1, 3))
                {
                    foreach (int z in Enumerable.Range(-1, 3))
                    {
                        Assert.That(animal, Is.LessThan(_order.Rank(Solid, (east + x, north + z))));
                    }
                }
            }
        }
    }

    [TestCase(8f, 8f)]
    [TestCase(1f, 15f)]
    [TestCase(15.5f, 0.5f)]
    public void BehindALoadingScreen_NothingStandsThere_BeforeAnyFloorThatReachesUnderIt(float x, float z)
    {
        // metres from the middle of the largest floor to its corner
        const int Reach = 6;
        _order = new ViewOrder { Arriving = true };
        _order.Look((x, z), false, (0f, 1f), 1d);
        _order.Hurry((50f, 14f), false);
        foreach (int east in Enumerable.Range(-120, 256))
        {
            foreach (int north in Enumerable.Range(-120, 256))
            {
                int floor = _order.Rank(Solid, ViewOrder.FloorCell((east, north), false, (x, z)));
                int highest = new[] { -Reach, Reach }
                    .SelectMany(a => new[] { -Reach, Reach }.Select(b => ViewOrder.CellOf(east + a, north + b, false)))
                    .Max(cell => _order.Rank(Animal, cell));
                Assert.That(floor, Is.GreaterThan(highest), $"floor at {east}, {north}");
            }
        }
    }

    [Test]
    public void BehindALoadingScreen_WhatIsNearDoesNotWaitForFartherWalls()
    {
        int before = _order.Rank(Animal, (2, 0));
        Assert.That(before, Is.LessThan(_order.Rank(Solid, (0, 3))));
        _order.Arriving = true;
        Assert.That(_order.Rank(Animal, (2, 0)), Is.GreaterThan(_order.Rank(Solid, (0, 3))));
        Assert.That(_order.Rank(Animal, (2, 0)), Is.LessThan(_order.Rank(Solid, (0, 2))));
        Assert.That(_order.Rank(Animal, (0, 9)), Is.LessThan(_order.Rank(Solid, (0, 10))), "far away as always");
    }

    [Test]
    public void TheInsideOfADungeon_IsFarAwayFromTheWorldBelowIt()
    {
        Assert.That(_order.Ring(ViewOrder.CellOf(8f, 8f, true)), Is.GreaterThan(1000));
        _order.Look((8f, 8f), true, (0f, 1f), 2d);
        Assert.That(_order.Ring(ViewOrder.CellOf(8f, 8f, true)), Is.Zero);
    }
}
