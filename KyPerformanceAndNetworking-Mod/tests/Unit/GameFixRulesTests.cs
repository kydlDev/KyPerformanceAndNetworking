// GameFixRulesTests.cs - unit tests: how often a failed zone is tried again (FIX-10), and where a raid is (FIX-24).

using KyPerformanceAndNetworking.Features.Fixes.Domain;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class GameFixRulesTests
{
    [Test]
    public void Again_TheThirdFailureIsTheLast()
    {
        var tries = new Retries<int>(3);
        Assert.That(tries.Again(7), Is.True);
        Assert.That(tries.Again(7), Is.True);
        Assert.That(tries.Again(7), Is.False);
        Assert.That(tries.Again(7), Is.False);
    }

    [Test]
    public void Again_EveryZoneCountsForItself()
    {
        var tries = new Retries<int>(2);
        tries.Again(1);
        Assert.That(tries.Again(2), Is.True);
        Assert.That(tries.Again(1), Is.False);
    }

    [Test]
    public void Clear_StartsAgain()
    {
        var tries = new Retries<int>(2);
        tries.Again(1);
        tries.Clear();
        Assert.That(tries.Again(1), Is.True);
    }

    [TestCase(0f, 0f, true)]
    [TestCase(95f, 0f, true)]
    [TestCase(-60f, 70f, true)]
    [TestCase(96f, 0f, false)]
    [TestCase(-70f, -70f, false)]
    public void Holds_TheCircleOfTheRaid(float east, float north, bool inside)
    {
        Assert.That(RaidArea.Holds(east, north, 96f), Is.EqualTo(inside));
    }
}
