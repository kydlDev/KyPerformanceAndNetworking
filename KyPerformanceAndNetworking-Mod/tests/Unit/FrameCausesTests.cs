// FrameCausesTests.cs - unit tests: a slow frame is blamed on what really took its time (OWN-10).

using KyPerformanceAndNetworking.Features.SlowFrames.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FrameCausesTests
{
    private static readonly string[] Nothing = new string[0];

    [Test]
    public void AModWithALargeShare_IsNamed_ASmallOneIsNot()
    {
        var causes = new FrameCauses();
        causes.Ran("Big Mod", 70d);
        causes.Ran("Big Mod", 20d);
        causes.Ran("Small Mod", 2d);
        string line = causes.FrameEnds(10d, 120d, Nothing);
        Assert.That(line, Does.Contain("120 ms").And.Contain("Big Mod 90 ms").And.Not.Contain("Small Mod"));
    }

    [Test]
    public void WithoutAModToBlame_TheLineSaysSo()
    {
        var causes = new FrameCauses();
        causes.Ran("Small Mod", 2d);
        Assert.That(causes.FrameEnds(1d, 500d, Nothing), Does.Contain("the game itself"));
        Assert.That(causes.FrameEnds(20d, 500d, new[] { "saving the world" }), Does.EndWith("saving the world"));
    }

    [Test]
    public void AUsualFrame_AndASecondOneAtOnce_WriteNothing()
    {
        var causes = new FrameCauses();
        Assert.That(causes.FrameEnds(1d, 30d, Nothing), Is.Null);
        Assert.That(causes.FrameEnds(2d, 90d, Nothing), Is.Not.Null);
        Assert.That(causes.FrameEnds(3d, 90d, Nothing), Is.Null);
        Assert.That(causes.FrameEnds(2d + FrameCauses.QuietSeconds, 90d, Nothing), Is.Not.Null);
    }

    [Test]
    public void TheWorkOfAnotherFrame_DoesNotCount()
    {
        var causes = new FrameCauses();
        causes.Ran("Big Mod", 90d);
        causes.FrameEnds(1d, 30d, Nothing);
        Assert.That(causes.FrameEnds(2d, 200d, Nothing), Does.Not.Contain("Big Mod"));
    }

    [Test]
    public void TheSummary_ComesAfterTenMinutes_AndBeginsAgain()
    {
        var causes = new FrameCauses();
        Assert.That(causes.Summary(1d), Is.Null);
        causes.Ran("Big Mod", 1200d);
        causes.FrameEnds(2d, 1300d, Nothing);
        Assert.That(causes.Summary(300d), Is.Null);
        string line = causes.Summary(1d + FrameCauses.SummarySeconds);
        Assert.That(line, Does.Contain("10 minutes").And.Contain("1 slow").And.Contain("1300 ms"));
        Assert.That(line, Does.Contain("Big Mod 2.0"));
        Assert.That(causes.Summary(1d + 2d * FrameCauses.SummarySeconds), Does.Contain("0 slow").And.Contain("none"));
    }

    [TestCase("some.other.mod", true)]
    [TestCase("own.mod", false)]
    [TestCase("com.kydldev.KydlCore", false)]
    [TestCase("", false)]
    public void OnlyOtherMods_AreWatched(string mod, bool watched)
    {
        Assert.That(WatchedMods.Watches(mod, "own.mod"), Is.EqualTo(watched));
    }
}
