// RoofGridTests.cs - unit tests: every square around the player is looked at, and none is taken for another (REN-28).

using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RoofGridTests
{
    [TestCase(10.5f, 53f, -3.5f, true, Description = "in the room")]
    [TestCase(10.5f, 54.9f, -3.5f, false, Description = "on the roof")]
    [TestCase(11.5f, 53f, -3.5f, false, Description = "one step outside")]
    [TestCase(138.5f, 53f, -3.5f, false, Description = "far away, at the same place of the table")]
    public void IsBelow_OnlyUnderTheRoof(float x, float y, float z, bool expected)
    {
        var grid = new RoofGrid();
        grid.Put((10, -4), 55f);
        Assert.That(grid.IsBelow(x, y, z), Is.EqualTo(expected));
    }

    [Test]
    public void ARound_LooksAtEverySquareOnce()
    {
        var squares = Enumerable.Range(0, RoofGrid.Squares).Select(i => RoofGrid.Square(i, -100.2f, 7.9f)).ToList();
        Assert.That(squares.Distinct().Count(), Is.EqualTo(RoofGrid.Squares));
        Assert.That(squares.Min(one => one.X), Is.EqualTo(-101 - RoofGrid.Reach));
        Assert.That(squares.Max(one => one.Z), Is.EqualTo(7 + RoofGrid.Reach));
    }

    [Test]
    public void ARound_FitsIntoTheTable()
    {
        var grid = new RoofGrid();
        var squares = Enumerable.Range(0, RoofGrid.Squares).Select(i => RoofGrid.Square(i, 900f, -900f)).ToList();
        squares.ForEach(one => grid.Put(one, 10f));
        Assert.That(squares.All(one => grid.IsBelow(one.X + 0.5f, 5f, one.Z + 0.5f)), Is.True);
    }

    [Test]
    public void Clear_ForgetsEveryRoof()
    {
        var grid = new RoofGrid();
        grid.Put((0, 0), 10f);
        grid.Clear();
        Assert.That(grid.IsBelow(0.5f, 1f, 0.5f), Is.False);
    }
}
