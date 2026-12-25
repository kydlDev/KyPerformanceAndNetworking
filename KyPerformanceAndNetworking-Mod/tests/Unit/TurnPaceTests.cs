// TurnPaceTests.cs - unit tests: a round takes the same time at any frame rate, and nothing is left out.

using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class TurnPaceTests
{
    private static int InSeconds(TurnPace pace, int count, int framesPerSecond, int seconds)
    {
        return Enumerable.Range(0, framesPerSecond * seconds).Sum(_ => pace.Turns(count, 1d / framesPerSecond));
    }

    [TestCase(30)]
    [TestCase(144)]
    [TestCase(500)]
    public void Turns_EverythingOnceInTheTimeOfARound(int framesPerSecond)
    {
        Assert.That(InSeconds(new TurnPace(2d, 300), 1000, framesPerSecond, 2), Is.EqualTo(1000).Within(1));
    }

    [Test]
    public void Turns_NeverMoreThanThereAre()
    {
        Assert.That(new TurnPace(2d, 300).Turns(7, 60d), Is.EqualTo(7));
        Assert.That(new TurnPace(2d, 300).Turns(0, 1d), Is.Zero);
    }

    [Test]
    public void Turns_ASlowFrameIsNotMadeSlower()
    {
        Assert.That(new TurnPace(2d, 300).Turns(50000, 1d), Is.EqualTo(300));
    }

    [Test]
    public void Turns_AfterAFreezeThereIsNoCrowd()
    {
        var pace = new TurnPace(2d, 300);
        pace.Turns(50000, 10d);
        Assert.That(pace.Turns(100, 0d), Is.Zero);
    }
}
