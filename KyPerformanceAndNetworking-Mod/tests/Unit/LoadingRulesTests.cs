// LoadingRulesTests.cs - unit tests of the order of zones and of the limits for removing and making (STR-03, STR-07).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LoadingRulesTests
{
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(5)]
    public void Around_EveryZoneOnce_FromTheInsideOut(int radius)
    {
        IReadOnlyList<KeyValuePair<int, int>> steps = ZoneOrder.Around(radius);
        int side = 2 * radius + 1;
        Assert.That(steps.Distinct().Count(), Is.EqualTo(side * side));
        Assert.That(steps, Has.Count.EqualTo(side * side));
        Assert.That(steps[0], Is.EqualTo(new KeyValuePair<int, int>(0, 0)));
        Assert.That(steps.Select(s => s.Key * s.Key + s.Value * s.Value), Is.Ordered);
        Assert.That(steps.All(s => s.Key >= -radius && s.Key <= radius && s.Value >= -radius && s.Value <= radius));
        Assert.That(ZoneOrder.Around(radius), Is.SameAs(steps));
    }

    [TestCase(0, 99d, false, true)]
    [TestCase(1, 1.9d, false, true)]
    [TestCase(1, 2d, false, false)]
    [TestCase(WorkLimit.MostRemovedInPlay, 0d, false, false)]
    [TestCase(WorkLimit.MostRemovedInPlay, 24d, true, true)]
    [TestCase(5, 25d, true, false)]
    [TestCase(WorkLimit.MostRemovedLoading, 0d, true, false)]
    public void MayRemove_AlwaysOneThenByTimeAndNumber(int removed, double spent, bool loading, bool expected)
    {
        double budget = loading ? WorkLimit.LoadingMs : WorkLimit.PlayMs;
        Assert.That(WorkLimit.MayRemove(removed, 0, spent, budget, loading), Is.EqualTo(expected));
    }

    [TestCase(0, 9999, false, true, Description = "one large ruin always goes")]
    [TestCase(1, WorkLimit.MostPartsInPlay, false, false, Description = "nothing more after a large ruin")]
    [TestCase(1, WorkLimit.MostPartsInPlay - 1, false, true)]
    [TestCase(1, 9999, true, true, Description = "nobody sees it behind a loading screen")]
    public void MayRemove_CountsTheParts(int removed, int parts, bool loading, bool expected)
    {
        Assert.That(WorkLimit.MayRemove(removed, parts, 0d, 1d, loading), Is.EqualTo(expected));
    }

    [TestCase(0, 99d, false, true)]
    [TestCase(1, 0d, false, false)]
    [TestCase(1, 24d, true, true)]
    [TestCase(1, 25d, true, false)]
    public void MayMakeZone_OneInPlay_MoreWhileLoading(int made, double spent, bool loading, bool expected)
    {
        Assert.That(WorkLimit.MayMakeZone(made, spent, loading), Is.EqualTo(expected));
    }
}
