// SmokeLimitTests.cs - unit tests: a base has all of its smoke, a thousand fires do not (SIM-28).

using KyPerformanceAndNetworking.Features.Ambience.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SmokeLimitTests
{
    [TestCase(0, true)]
    [TestCase(280, true, Description = "thirty fires, as in the game")]
    [TestCase(SmokeLimit.Most - 1, true)]
    [TestCase(SmokeLimit.Most, false)]
    [TestCase(6000, false)]
    public void MayMakeOne_OnlyBelowTheLimit(int alive, bool expected)
    {
        Assert.That(SmokeLimit.MayMakeOne(alive), Is.EqualTo(expected));
    }
}
