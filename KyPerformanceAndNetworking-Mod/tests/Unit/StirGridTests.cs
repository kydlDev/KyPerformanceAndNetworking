// StirGridTests.cs - unit tests: whom a change of support wakes up (SIM-27).

using KyPerformanceAndNetworking.Features.Buildings.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class StirGridTests
{
    [TestCase(100f, 30f, 200f, true)]
    [TestCase(106f, 30f, 200f, true)]
    [TestCase(100f, 36f, 194f, true)]
    [TestCase(100f, 45f, 200f, false)]
    [TestCase(115f, 30f, 200f, false)]
    [TestCase(-100f, 30f, 200f, false)]
    public void Added_WakesOnlyWhatCanTouchIt(float east, float up, float north, bool wakes)
    {
        var grid = new StirGrid();
        int before = grid.NumberAt(east, up, north);
        grid.Added(100f, 30f, 200f, 1.5f);
        Assert.That(grid.NumberAt(east, up, north) != before, Is.EqualTo(wakes));
    }

    [Test]
    public void Added_AlwaysReachesAPieceThatTouches()
    {
        for (float at = -20f; at < 20f; at += 0.37f)
        {
            var grid = new StirGrid();
            grid.Added(at, at, at, 2f);
            Assert.That(grid.NumberAt(at + 6.9f, at, at), Is.Not.Zero, $"east of {at}");
            Assert.That(grid.NumberAt(at, at - 6.9f, at), Is.Not.Zero, $"below {at}");
            Assert.That(grid.NumberAt(at, at, at + 6.9f), Is.Not.Zero, $"north of {at}");
        }
    }

    [TestCase(100f, 100f, true)]
    [TestCase(100f, 100.05f, true)]
    [TestCase(100f, 99.8f, false)]
    [TestCase(100f, 90f, false)]
    public void MaySleep_IgnoresAChangeThatDoesNotMatter(float before, float after, bool sleeps)
    {
        Assert.That(PieceRest.MaySleep(before, after, 60f, false, PieceRest.Tolerance(10f)), Is.EqualTo(sleeps));
    }

    [Test]
    public void MaySleep_WithoutATolerance_NeedsTheSameNumber()
    {
        Assert.That(PieceRest.MaySleep(100f, 100.0001f, 60f, false), Is.False);
        Assert.That(PieceRest.MaySleep(100f, 100f, 60f, false), Is.True);
    }
}
