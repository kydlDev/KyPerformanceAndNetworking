// LateHitTests.cs - unit tests: a late blow is judged for the moment it was dealt, within limits (OWN-12).

using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LateHitTests
{
    [TestCase(true, true, 80d, 0.08f)]
    [TestCase(true, true, 900d, 0.2f)]
    [TestCase(true, true, -5d, 0f)]
    [TestCase(true, true, double.NaN, 0f)]
    [TestCase(true, false, 80d, 0f)]
    [TestCase(false, true, 80d, 0f)]
    public void OnlyCreaturesOfOtherPcs_GetADelay(bool creature, bool elsewhere, double way, float expected)
    {
        Assert.That(LateHit.Delay(creature, elsewhere, way), Is.EqualTo(expected).Within(0.0001f));
    }

    [TestCase(0.3f, 0.1f, 0.2f)]
    [TestCase(0.05f, 0.1f, 0f)]
    [TestCase(-1f, 0.1f, -1f)]
    [TestCase(0.3f, 0f, 0.3f)]
    public void TheShield_CountsFromTheBlow(float up, float delay, float expected)
    {
        Assert.That(LateHit.ShieldUp(up, delay), Is.EqualTo(expected).Within(0.0001f));
    }

    [TestCase(0.05d, 0.1f, true)]
    [TestCase(0.11d, 0.1f, false)]
    [TestCase(0.05d, 0f, false)]
    [TestCase(double.PositiveInfinity, 0.2f, false)]
    [TestCase(-1d, 0.2f, false)]
    public void ADodge_CountsOnlyWhileTheBlowWasOnItsWay(double since, float delay, bool expected)
    {
        Assert.That(LateHit.WasDodged(since, delay), Is.EqualTo(expected));
    }
}
