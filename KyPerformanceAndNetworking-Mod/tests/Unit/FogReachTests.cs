// FogReachTests.cs - unit tests: only what the fog hides completely is left out (REN-37).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FogReachTests
{
    [TestCase(0.02f, true)]
    [TestCase(0.05f, true)]
    [TestCase(0.03f, false)]
    [TestCase(0.2f, false)]
    public void BeyondIt_NothingIsLeftToSee(float density, bool squared)
    {
        double metres = FogReach.Metres(density, squared);
        double way = metres * density;
        Assert.That(metres, Is.GreaterThan(0d));
        Assert.That(Math.Exp(squared ? -way * way : -way), Is.LessThan(1d / 4096d));
    }

    [TestCase(0f)]
    [TestCase(0.0001f)]
    public void ThinFog_LeavesNothingOut(float density)
    {
        Assert.That(FogReach.Metres(density, true), Is.EqualTo(FogReach.All));
        Assert.That(FogReach.Metres(density, false), Is.EqualTo(FogReach.All));
    }

    [Test]
    public void VeryThickFog_KeepsWhatIsBesideHim()
    {
        Assert.That(FogReach.Metres(5f, true), Is.EqualTo(40f));
    }

    [TestCase(0f, 0f, false)]
    [TestCase(0f, 300f, true)]
    [TestCase(300f, 0f, true)]
    [TestCase(100f, 101f, false)]
    [TestCase(100f, 103f, true)]
    public void TheCameraIsOnlyTold_WhenItMatters(float before, float now, bool told)
    {
        Assert.That(FogReach.IsWorthIt(before, now), Is.EqualTo(told));
    }
}
