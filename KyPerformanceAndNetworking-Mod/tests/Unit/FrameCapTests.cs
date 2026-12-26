// FrameCapTests.cs - Checks which frame screen sync or a frame limit allows, and that taken steps come back under it.

using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using NUnit.Framework;

namespace KyPerformanceAndNetworking.Tests.Unit;

[TestFixture]
public class FrameCapTests
{
    [TestCase(1, 60d, 0, 16.67d)]
    [TestCase(2, 60d, 0, 33.33d)]
    [TestCase(1, 144d, 60, 6.94d)]
    [TestCase(0, 144d, 60, 16.67d)]
    [TestCase(0, 144d, -1, 0d)]
    [TestCase(1, 0d, 60, 0d)]
    public void TheShortestFrame_ComesFromSyncFirst_ThenFromTheLimit(int sync, double refresh, int limit, double ms)
    {
        Assert.That(FrameCap.Ms(sync, refresh, limit), Is.EqualTo(ms).Within(0.01d));
    }

    [TestCase(16.7d, 16.67d, true)]
    [TestCase(20d, 16.67d, false)]
    [TestCase(20d, 0d, false)]
    public void AFrameAtTheLimit_IsHeldBack(double frame, double cap, bool holds)
    {
        Assert.That(FrameCap.Holds(frame, cap), Is.EqualTo(holds));
    }

    // 60 frames wanted on a screen with 60 pictures: a frame can never be a fifth shorter than wanted
    [Test]
    public void WithScreenSyncAtTheWantedRate_TakenSteps_ComeBack()
    {
        double cap = FrameCap.Ms(1, 60d, 0);
        var governor = new Governor(1);
        foreach (int second in Enumerable.Range(0, Governor.BadSeconds))
        {
            governor.Second(second, 25d, cap, FrameCap.Holds(25d, cap));
        }

        Assert.That(governor.Taken, Has.Count.EqualTo(1));
        foreach (int second in Enumerable.Range(10, Governor.TrySeconds + Governor.GoodSeconds))
        {
            governor.Second(second, cap, cap, FrameCap.Holds(cap, cap));
        }

        Assert.That(governor.Taken, Is.Empty);
    }
}
