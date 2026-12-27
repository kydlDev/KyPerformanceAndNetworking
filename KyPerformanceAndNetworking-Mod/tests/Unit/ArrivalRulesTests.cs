// ArrivalRulesTests.cs - unit tests: when a loading screen may end (STR-17).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ArrivalRulesTests
{
    [TestCase(0, CreationPace.Nearest, false, TestName = "Nearest20000_ButSomethingIsMissingRightAroundHim")]
    [TestCase(1, CreationPace.Nearest, true, TestName = "Nearest20000_AreEnough")]
    [TestCase(1, CreationPace.Nearest - 1, false, TestName = "FewerThan20000_TheNextRingComesToo")]
    public void NearIsThere_WithTheNearestTwentyThousand(int firstRing, int made, bool there)
    {
        Assert.That(ArrivalRules.NearIsThere(true, firstRing, ArrivalRules.Many, made), Is.EqualTo(there));
        Assert.That(ArrivalRules.NearIsThere(false, firstRing, ArrivalRules.Many, made), Is.False);
    }

    [TestCase(false, 9, 0, false)]
    [TestCase(true, 4, 5000, false)]
    [TestCase(true, 5, 5000, true)]
    [TestCase(true, 1, 30000, false)]
    [TestCase(true, 2, 30000, true)]
    public void NearIsThere_FarThingsMayStillBeMissing(bool knowsAll, int firstRing, int standing, bool there)
    {
        Assert.That(ArrivalRules.NearIsThere(knowsAll, firstRing, standing), Is.EqualTo(there));
    }

    [TestCase(false, 60f, true)]
    [TestCase(false, 70f, false)]
    [TestCase(true, 109f, true, Description = "a wall 64 m away stands on the ground of a zone whose middle is here")]
    [TestCase(true, 140f, false)]
    public void MustBeSent_TheGroundFromFartherAway(bool ground, float metres, bool expected)
    {
        Assert.That(ArrivalRules.MustBeSent(ground, metres), Is.EqualTo(expected));
    }

    [TestCase(3d, true, true, 0d, true)]
    [TestCase(2d, true, true, 9d, false)]
    [TestCase(7d, false, true, 9d, false)]
    [TestCase(3d, true, false, 9d, false)]
    [TestCase(5d, true, false, 1d, false)]
    [TestCase(5d, true, false, 2d, true)]
    public void MayEnd_OnlyWhenEverythingIsThere(double waited, bool ground, bool known, double quiet, bool ends)
    {
        Assert.That(ArrivalRules.MayEnd(waited, ground, known, quiet), Is.EqualTo(ends));
    }
}
