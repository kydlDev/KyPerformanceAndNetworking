// HiddenRulesTests.cs - unit tests: what a wall hides goes after some looks and comes back at once (REN-05).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HiddenRulesTests
{
    [Test]
    public void Hidden_OnlyAfterSeveralLooksAndBackAtOnce()
    {
        int misses = 0;
        for (int i = 0; i < HiddenRules.Looks; i++)
        {
            Assert.That(HiddenRules.IsHidden(misses), Is.False);
            misses = HiddenRules.Next(misses, false);
        }

        Assert.That(HiddenRules.IsHidden(misses), Is.True);
        Assert.That(HiddenRules.IsHidden(HiddenRules.Next(misses, false)), Is.True);
        Assert.That(HiddenRules.IsHidden(HiddenRules.Next(misses, true)), Is.False);
    }

    [TestCase(0)]
    [TestCase(5)]
    [TestCase(1000)]
    public void TheLooksBeforeItGoes_ReachAllPlaces(int first)
    {
        IEnumerable<(float X, float Y, float Z)> places = Enumerable.Range(first, HiddenRules.Looks)
            .SelectMany(look => Enumerable.Range(0, HiddenRules.Rays).Select(ray => HiddenRules.Place(look, ray)));
        Assert.That(places.Distinct().Count(), Is.EqualTo(HiddenRules.Places));
    }

    [TestCase(0.05f, false)]
    [TestCase(0.5f, true)]
    public void HasMoved_NotByItsSwaying(float metres, bool expected)
    {
        Assert.That(HiddenRules.HasMoved(metres), Is.EqualTo(expected));
    }

    [TestCase(1f, false)]
    [TestCase(2f, true)]
    public void IsCalm_AfterAllWasLookedAt(float seconds, bool expected)
    {
        Assert.That(HiddenRules.IsCalm(seconds), Is.EqualTo(expected));
    }

    [TestCase(2)]
    [TestCase(4)]
    public void Rest_IsLongerOnAPcWithFewCores(int cores)
    {
        Assert.That(HiddenRules.Rest(cores), Is.GreaterThan(HiddenRules.Rest(8)));
    }

    [TestCase(5f, true)]
    [TestCase(20f, false)]
    public void KeepsShadow_OnlyNearThePlayer(float distance, bool expected)
    {
        Assert.That(HiddenRules.KeepsShadow(distance), Is.EqualTo(expected));
    }

    [TestCase("woodwall", true)]
    [TestCase("stone_wall_2x1", true)]
    [TestCase("blackmarble_2x2x1", true)]
    [TestCase("wood_floor", true)]
    [TestCase("darkwood_roof", true)]
    [TestCase("iron_wall_2x2", false, Description = "a grate")]
    [TestCase("iron_floor_2x2", false, Description = "a grate")]
    [TestCase("crystal_wall_1x1", false, Description = "one looks through it")]
    [TestCase("piece_walltorch", false)]
    [TestCase("piece_sharpstakes", false)]
    [TestCase("wood_door", false, Description = "it may be open")]
    [TestCase("piece_blackmarble_bench", false)]
    [TestCase("SomethingOfAnotherMod", false, Description = "unknown: drawn rather than missing")]
    public void Blocks_OnlyWhatIsSurelyClosed(string name, bool expected)
    {
        Assert.That(WallRules.Blocks(name), Is.EqualTo(expected));
    }
}
