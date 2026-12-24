// PathTurnsTests.cs - unit tests: a herd does not look for its way in one frame, and nobody waits long (SIM-11).

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.Creatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PathTurnsTests
{
    private const float Far = 10f;

    [Test]
    public void Herd_FourPerFrame_TheOthersKeepTheirWay()
    {
        var turns = new PathTurns();
        int waiting = Enumerable.Range(0, 30).Count(_ => turns.Waits(1, false, true, 1.1d, Far));
        Assert.That(waiting, Is.EqualTo(30 - PathTurns.Most));
        Assert.That(turns.Waits(2, false, true, 1.1d, Far), Is.False, "a new frame");
    }

    [Test]
    public void BossesAndFirstWays_NeverWait()
    {
        var turns = new PathTurns();
        for (int i = 0; i < 10; i++)
        {
            Assert.That(turns.Waits(1, true, true, 1.1d, Far), Is.False);
            Assert.That(turns.Waits(1, false, false, 1.1d, Far), Is.False);
        }
    }

    [Test]
    public void WhoNeedsNoNewWay_TakesNoTurn()
    {
        var turns = new PathTurns();
        for (int i = 0; i < 10; i++)
        {
            Assert.That(turns.Waits(1, false, true, 0.5d, Far), Is.False);
            Assert.That(turns.Waits(1, false, true, 4d, 0.2f), Is.False);
        }

        Assert.That(turns.Waits(1, false, true, 1.1d, Far), Is.False);
    }

    [Test]
    public void Crowd_EverybodyGetsItsWayInTime()
    {
        var turns = new PathTurns();
        double[] last = new double[300];
        double longest = 0d;
        for (int frame = 1; frame < 1500; frame++)
        {
            double now = frame * 0.02d;
            for (int i = 0; i < last.Length; i++)
            {
                double since = now - last[i];
                if (since >= 1d && !turns.Waits(frame, false, true, since, Far))
                {
                    longest = Math.Max(longest, since);
                    last[i] = now;
                }
            }
        }

        Assert.That(longest, Is.LessThanOrEqualTo(1d + PathTurns.LongestWait + 0.03d));
    }
}
