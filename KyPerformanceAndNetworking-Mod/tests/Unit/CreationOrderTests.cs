// CreationOrderTests.cs - unit tests: near animals do not wait for a whole city, and nothing comes before its floor.

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CreationOrderTests
{
    private const int Animal = 0;
    private const int Urgent = 1;
    private const int Solid = 2;
    private const int Ground = 3;

    [Test]
    public void TheGround_ComesFirst_HoweverFar()
    {
        Assert.That(CreationOrder.Rank(Ground, 9, 9 + 1), Is.GreaterThan(CreationOrder.Rank(Solid, 0, 0 + 1)));
    }

    [Test]
    public void ANearAnimal_ComesBeforeFarWalls()
    {
        Assert.That(CreationOrder.Rank(Animal, 0, 0 + 1), Is.GreaterThan(CreationOrder.Rank(Solid, 2, 2 + 1)));
        Assert.That(CreationOrder.Rank(Animal, 3, 3 + 1), Is.GreaterThan(CreationOrder.Rank(Solid, 5, 5 + 1)));
    }

    [Test]
    public void NothingComesBeforeTheSolidThings_OfItsRingAndTheNext()
    {
        foreach (int ring in Enumerable.Range(0, 12))
        {
            foreach (int kind in new[] { Animal, Urgent })
            {
                Assert.That(CreationOrder.Rank(kind, ring, ring + 1),
                    Is.LessThan(CreationOrder.Rank(Solid, ring, ring + 1)));
                Assert.That(CreationOrder.Rank(kind, ring, ring + 1),
                    Is.LessThan(CreationOrder.Rank(Solid, ring + 1, ring + 1 + 1)));
            }
        }
    }

    [Test]
    public void FarAway_TheOrderOfTheGameCounts()
    {
        var kinds = new List<int> { Animal, Urgent, Solid };
        CreationOrder.AllRings = false;
        try
        {
            Assert.That(kinds.Select(kind => CreationOrder.Rank(kind, 8, 8 + 1)), Is.EqualTo(kinds));
        }
        finally
        {
            CreationOrder.AllRings = true;
        }

        Assert.That(CreationOrder.Rank(Animal, 8, 8 + 1), Is.GreaterThan(CreationOrder.Rank(Solid, 10, 10 + 1)), "who" +
            "le rings");
    }

    [TestCase(0, 0, true)]
    [TestCase(1, -1, true)]
    [TestCase(2, 0, false)]
    [TestCase(0, -2, false)]
    public void TheInsideOfADungeon_WaitsUntilThePlayerIsBesideIt(int east, int north, bool near)
    {
        Assert.That(CreationOrder.IsNearInside(10 + east, 5 + north, 10, 5), Is.EqualTo(near));
    }
}
