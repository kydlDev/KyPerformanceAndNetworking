// PathMapRulesTests.cs - unit tests: when a path map is built again (SIM-11).

using KyPerformanceAndNetworking.Features.Creatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PathMapRulesTests
{
    [Test]
    public void NeverBuilt_IsBuilt()
    {
        Assert.That(new PathMapRules().MustBuild(0, 0, -1d, 5d), Is.True);
    }

    [Test]
    public void Unchanged_IsBuiltOnceAMinute()
    {
        var rules = new PathMapRules();
        Assert.That(rules.MustBuild(0, 0, 100d, 106d), Is.False);
        Assert.That(rules.MustBuild(0, 0, 100d, 161d), Is.True);
    }

    [Test]
    public void Changed_IsBuiltForAWhile()
    {
        var rules = new PathMapRules();
        rules.Changed(3f, -5f, 0f, 110d);
        Assert.That(rules.MustBuild(0, 0, 100d, 112d), Is.True, "changed after it was built");
        Assert.That(rules.MustBuild(0, 0, 112d, 118d), Is.True, "a tree may still be falling");
        Assert.That(rules.MustBuild(0, 0, 131d, 137d), Is.False);
        Assert.That(rules.MustBuild(3, 0, 100d, 112d), Is.False, "far away");
    }

    [Test]
    public void Changed_NearABorder_CountsOnBothSides()
    {
        var rules = new PathMapRules();
        rules.Changed(15f, 0f, 0f, 10d);
        Assert.That(rules.MustBuild(0, 0, 5d, 12d), Is.True);
        Assert.That(rules.MustBuild(1, 0, 5d, 12d), Is.True);
        Assert.That(rules.MustBuild(-1, 0, 5d, 12d), Is.False);
    }

    [Test]
    public void Changed_Ground_CountsForAllItsPieces()
    {
        var rules = new PathMapRules();
        rules.Changed(0f, 0f, 32f, 10d);
        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                Assert.That(rules.MustBuild(x, z, 5d, 12d), Is.True);
            }
        }

        Assert.That(rules.MustBuild(2, 0, 5d, 12d), Is.False);
    }
}
