// EarlyStartTrialTests.cs - unit tests: the faster way stays, and both are tried again after a minute (REN-13).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class EarlyStartTrialTests
{
    private const int Whole = 2 * (EarlyStartTrial.Settling + EarlyStartTrial.Frames);

    private static EarlyStartTrial After(double usual, double early)
    {
        var trial = new EarlyStartTrial();
        for (int i = 0; i < Whole; i++)
        {
            trial.Frame(trial.IsEarly ? early : usual, 0d);
        }

        return trial;
    }

    [TestCase(20d, 14d, true)]
    [TestCase(20d, 19.8d, false)]
    [TestCase(20d, 24d, false)]
    public void Frame_TheFasterWayStays(double usual, double early, bool expected)
    {
        EarlyStartTrial trial = After(usual, early);
        Assert.That(trial.IsEarly, Is.EqualTo(expected));
        Assert.That(trial.UsualMs, Is.EqualTo(usual));
        Assert.That(trial.EarlyMs, Is.EqualTo(early));
    }

    [Test]
    public void Frame_AMinuteLaterBothAreTriedAgain()
    {
        EarlyStartTrial trial = After(20d, 14d);
        Assert.That(trial.Frame(14d, EarlyStartTrial.SecondsUntilNext - 1d), Is.True);
        Assert.That(trial.Frame(14d, EarlyStartTrial.SecondsUntilNext), Is.False);
        for (int i = 0; i < Whole; i++)
        {
            trial.Frame(trial.IsEarly ? 21d : 20d, EarlyStartTrial.SecondsUntilNext);
        }

        Assert.That(trial.IsEarly, Is.False);
    }

    [Test]
    public void Frame_ASingleLongFrameDoesNotDecide()
    {
        var trial = new EarlyStartTrial();
        for (int i = 0; i < Whole; i++)
        {
            trial.Frame(i == EarlyStartTrial.Settling + 3 ? 500d : 10d, 0d);
        }

        Assert.That(trial.IsEarly, Is.False);
    }
}
