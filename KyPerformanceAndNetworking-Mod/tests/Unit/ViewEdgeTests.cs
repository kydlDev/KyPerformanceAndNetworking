// ViewEdgeTests.cs - unit tests: what comes first on the screen, with numbers that can be checked by hand (STR-02,
// STR-28).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ViewEdgeTests
{
    [Test]
    public void FloorCell_InsideADungeon_IsAnotherOne()
    {
        Assert.That(ViewOrder.FloorCell((100f, 100f), false, (100f, 100f)), Is.EqualTo((6, 6)));
        Assert.That(ViewOrder.FloorCell((100f, 100f), true, (100f, 100f)), Is.EqualTo((6, 10006)));
    }

    [TestCase(4, 0)]
    [TestCase(0, 4)]
    public void Ring_LooksTwoSecondsAhead(int east, int north)
    {
        var order = new ViewOrder();
        order.Look((0f, 0f), false, (0f, 1f), 0d);

        // 32 metres in two seconds: in two more he is 64 metres away
        order.Look((east * 8f, north * 8f), false, (0f, 1f), 2d);
        Assert.That(order.Ring((east, north)), Is.Zero);
    }

    [TestCase(0f, 2f, 0f, 1f)]
    [TestCase(2f, 0f, 1f, 0f)]
    [TestCase(0.2f, 0f, 1f, 0f)]
    [TestCase(0f, 0.2f, 0f, 1f)]
    [TestCase(3f, 3f, 1f, 1f)]
    public void Rank_OnlyTheDirectionOfTheLookCounts(float east, float north, float sameEast, float sameNorth)
    {
        ViewOrder one = LookingAt(east, north);
        ViewOrder same = LookingAt(sameEast, sameNorth);
        for (int x = -12; x <= 12; x++)
        {
            for (int y = -12; y <= 12; y++)
            {
                Assert.That(one.Rank(0, (x, y)), Is.EqualTo(same.Rank(0, (x, y))), $"{x}, {y}");
            }
        }
    }

    [Test]
    public void Rank_WithoutADirection_NothingIsBehind()
    {
        ViewOrder nowhere = LookingAt(0f, 0f);
        Assert.That(nowhere.Rank(0, (0, 8)), Is.EqualTo(LookingAt(0f, 1f).Rank(0, (0, 8))));
        Assert.That(nowhere.Rank(0, (0, -8)), Is.EqualTo(LookingAt(0f, -1f).Rank(0, (0, -8))));
    }

    /// The higher number comes first. The player stands far from the middle of the world, so a mistake with his own
    /// place shows.
    [Test]
    public void Rank_InFrontComesBeforeBehind_WhereverHeStands()
    {
        var order = new ViewOrder();
        order.Look((800f, 1600f), false, (1f, 0f), 0d);
        Assert.That(order.Rank(0, (58, 100)), Is.GreaterThan(order.Rank(0, (42, 100))));
        order.Look((800f, 1600f), false, (0f, 1f), 1d);
        Assert.That(order.Rank(0, (50, 108)), Is.GreaterThan(order.Rank(0, (50, 92))));
    }

    [Test]
    public void Panorama_ByHand()
    {
        var picture = new Panorama();
        picture.Clear();
        picture.Add(0f, 50f, 100f, 5f);
        picture.Add(100f, 0f, 0f, 4.7f);

        // the first one is 112 metres away, so it looks a little smaller
        Assert.That(picture.Seen(9), Is.EqualTo(new[] { 1, 0 }));
        picture.Clear();
        picture.Add(0f, 0f, 10f, 1f);
        picture.Add(10f, 0f, 0f, 1f);
        Assert.That(picture.Seen(9), Is.EqualTo(new[] { 0, 1 }));
        picture.Clear();
        picture.Add(0f, 0f, 6f, 5f);
        Assert.That(picture.Seen(9), Is.Empty, "the player stands in it");
    }

    /// A thing of one metre, ten metres in front, covers nine places of the picture to each side.
    [TestCase(9.2f, 0f, true)]
    [TestCase(3f, 0f, false)]
    [TestCase(5.83f, 0f, false)]
    [TestCase(-5.2f, 0f, false)]
    [TestCase(0f, 5.83f, false)]
    [TestCase(0f, 9.2f, true)]
    public void Panorama_WhatIsBehind_IsNotSeen(float east, float up, bool seen)
    {
        var picture = new Panorama();
        picture.Clear();
        picture.Add(0f, 0f, 10f, 1f);
        picture.Add(east, up, 100f, 0.3f);
        Assert.That(picture.Seen(9), Is.EqualTo(seen ? new[] { 0, 1 } : new[] { 0 }));
    }

    private static ViewOrder LookingAt(float east, float north)
    {
        var order = new ViewOrder();
        order.Look((0f, 0f), false, (east, north), 0d);
        return order;
    }
}
