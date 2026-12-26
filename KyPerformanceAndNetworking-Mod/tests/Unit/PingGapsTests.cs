// PingGapsTests.cs - unit tests: a game that stands still is seen from its signs of life (OWN-09).

using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PingGapsTests
{
    private const double Frame = 0.02d;

    private static PingGaps After(double gap, double ownFrame)
    {
        var gaps = new PingGaps();
        gaps.See(1L, 0.5d, Frame);
        gaps.See(1L, gap, Frame);
        gaps.See(1L, 0d, ownFrame);
        return gaps;
    }

    [TestCase(1.05d, 0)]
    [TestCase(2.4d, 1)]
    public void ASignOfLifeThatComesLate_IsAPause(double gap, int pauses)
    {
        Assert.That(After(gap, Frame).Take(1L), Is.EqualTo(pauses));
    }

    [Test]
    public void WhenTheServerItselfStoodStill_NobodyIsBlamed()
    {
        Assert.That(After(2.4d, 0.5d).Take(1L), Is.Zero);
    }

    [Test]
    public void EachPause_CountsOnce_AndForOnePlayer()
    {
        PingGaps gaps = After(2.4d, Frame);
        Assert.That(gaps.Take(2L), Is.Zero);
        Assert.That(gaps.Take(1L), Is.EqualTo(1));
        Assert.That(gaps.Take(1L), Is.Zero);
    }
}
