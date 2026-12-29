// FarAwayTests.cs - unit tests: far players, far ground and tiles ahead (CRW-10, REN-19, STR-13).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.FarView.Domain;
using KyPerformanceAndNetworking.Features.Figures.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: far players, far ground and tiles ahead (CRW-10, REN-19, STR-13).</summary>
[TestFixture]
internal sealed class FarAwayTests
{
    [Test]
    public void Distant_NeverWithinWhatTheGameCounts_AndOnlyWithAKnownLook()
    {
        Assert.That(DistantRules.Nearest, Is.GreaterThan(DistantRules.Counted));
        Assert.That(DistantRules.IsDistant(false, 150f, true), Is.True);
        Assert.That(DistantRules.IsDistant(false, 140f, true), Is.False);
        Assert.That(DistantRules.IsDistant(true, 140f, true), Is.True);
        Assert.That(DistantRules.IsDistant(true, 129f, true), Is.False);
        Assert.That(DistantRules.IsDistant(false, 500f, false), Is.False);
    }

    [Test]
    public void ChangedGround_IsTheAverageAroundAPoint()
    {
        float[] changes = new float[65 * 65];
        changes[32 * 65 + 32] = 9f;
        Assert.That(ChangeRules.Around(changes, 0f, 0f, 1f), Is.EqualTo(9f));
        Assert.That(ChangeRules.Around(changes, 1f, 0f, 1f), Is.EqualTo(0f));
        Assert.That(ChangeRules.Around(changes, 1f, 0f, 2f), Is.EqualTo(1f).Within(0.001f));
        Assert.That(ChangeRules.Around(changes, 32f, -32f, 10f), Is.EqualTo(0f));
    }

    [Test]
    public void TilesAhead_LieInHisWay_JustOutsideOfHisReach()
    {
        List<(int X, int Y)> tiles = TilesAhead.Of(5, 5, 2, 10f, 0f);
        Assert.That(tiles, Has.Count.EqualTo(TilesAhead.OnTheWay));
        Assert.That(tiles.All(one => one.X == 8), Is.True);
        Assert.That(tiles, Is.Unique);
        Assert.That(TilesAhead.Of(5, 5, 2, 1f, 1f), Is.Empty);
    }
}
