// GroundRulesTests.cs - unit tests: ground is built again when needed, double records are joined (STR-09, STR-12).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class GroundRulesTests
{
    [Test]
    public void BuiltShape_New_MatchesNothing()
    {
        Assert.That(new BuiltShape().Matches(new[] { 1f }, 0f, 0f, 0f), Is.False);
    }

    [Test]
    public void BuiltShape_SameHeights_Matches()
    {
        var shape = new BuiltShape();
        shape.Remember(new[] { 1f, 2f }, 64f, 0f, 128f);
        Assert.That(shape.Matches(new[] { 1f, 2f }, 64f, 0f, 128f), Is.True);
        Assert.That(shape.Matches(new[] { 1f, 2.0001f }, 64f, 0f, 128f), Is.False, "one height");
        Assert.That(shape.Matches(new[] { 1f, 2f }, 64f, 0f, 192f), Is.False, "far land moves");
        Assert.That(shape.Matches(new[] { 1f }, 64f, 0f, 128f), Is.False, "other size");
    }

    [Test]
    public void BuiltShape_KeepsItsOwnCopy()
    {
        var shape = new BuiltShape();
        float[] heights = { 1f, 2f };
        shape.Remember(heights, 0f, 0f, 0f);
        heights[0] = 5f;
        Assert.That(shape.Matches(heights, 0f, 0f, 0f), Is.False);
    }

    [Test]
    public void BuiltShape_NewHeights_AreNotDrawnYet()
    {
        var shape = new BuiltShape { Drawn = true };
        shape.Remember(new[] { 1f }, 0f, 0f, 0f);
        Assert.That(shape.Drawn, Is.False);
    }

    [Test]
    public void Keeper_HasTheMostChanges()
    {
        Assert.That(DoubleEdits.Keeper(new[] { 3, 9, 9, 1 }), Is.EqualTo(1));
    }

    [Test]
    public void TakeOver_OnlyWhatTheKeeperHasNotChanged()
    {
        bool[] mine = { true, false, false };
        float[] heights = { 1f, 0f, 0f };
        bool[] others = { true, true, false };
        float[] otherHeights = { 7f, 8f, 0f };
        int taken = DoubleEdits.TakeOver(mine, others, point => heights[point] = otherHeights[point]);
        Assert.That(taken, Is.EqualTo(1));
        Assert.That(heights, Is.EqualTo(new[] { 1f, 8f, 0f }));
        Assert.That(mine, Is.EqualTo(new[] { true, true, false }));
        Assert.That(DoubleEdits.TakeOver(mine, others, _ => Assert.Fail("a second time")), Is.Zero);
    }
}
