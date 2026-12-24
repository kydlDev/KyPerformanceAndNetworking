// GovernorTests.cs - unit tests: the frame rate is kept in small, tested steps (FND-10).

using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class GovernorTests
{
    private const double Wanted = 1000d / 60d;

    [Test]
    public void FastEnough_TakesNothing()
    {
        var governor = new Governor(5);
        for (int second = 0; second < 300; second++)
        {
            Assert.That(governor.Second(second, 15d, Wanted, false), Is.False);
        }
    }

    [Test]
    public void AShortSlowTime_TakesNothing()
    {
        var governor = new Governor(5);
        for (int second = 0; second < 300; second++)
        {
            governor.Second(second, second % 10 < 3 ? 30d : 15d, Wanted, false);
        }

        Assert.That(governor.Taken, Is.Empty);
    }

    [Test]
    public void Slow_TakesStepsUntilItIsFastEnough()
    {
        var governor = new Governor(5);
        for (int second = 0; second < 200; second++)
        {
            governor.Second(second, 22d - (governor.Taken.Count * 2d), Wanted, false);
        }

        Assert.That(governor.Taken, Is.EqualTo(new[] { 0, 1 }), "18 ms is within 8 % of the wanted 16.7");
    }

    [Test]
    public void AStepThatDoesNotHelp_GoesBack_AndIsLeftOut()
    {
        var governor = new Governor(3);
        for (int second = 0; second < 100; second++)
        {
            governor.Second(second, governor.Taken.Contains(2) ? 17d : 25d, Wanted, false);
        }

        Assert.That(governor.Taken, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void ALongGoodTime_GivesBackOneAfterTheOther()
    {
        var governor = new Governor(5);
        int second = 0;
        for (; second < 60; second++)
        {
            governor.Second(second, 30d - (governor.Taken.Count * 2d), Wanted, false);
        }

        int most = governor.Taken.Count;
        Assert.That(most, Is.GreaterThan(1));
        for (int i = 0; i <= Governor.GoodSeconds + Governor.TrySeconds; i++)
        {
            governor.Second(second++, Wanted, Wanted, true);
        }

        Assert.That(governor.Taken.Count, Is.EqualTo(most - 1));
    }

    [Test]
    public void ALimitedFrameRate_IsNotSlow()
    {
        var governor = new Governor(5);
        bool changed = Enumerable.Range(0, 60).Any(second => governor.Second(second, 33d, Wanted, true));
        Assert.That(changed, Is.False, "a limit of 30 is what the player set");
    }
}
