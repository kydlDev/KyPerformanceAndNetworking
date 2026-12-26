// SendScheduleTests.cs - unit tests: players get their turns at a steady pace (NET-01).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SendScheduleTests
{
    private const double Interval = 0.05d;

    /// Turns per second and player when a server with this frame rate runs for ten seconds.
    private static double[] TurnsPerSecond(int players, double fps)
    {
        var schedule = new SendSchedule<string>();
        var peers = Enumerable.Range(0, players).Select(i => $"player {i}").ToList();
        int[] turns = new int[players];
        const int Seconds = 10;
        for (int frame = 0; frame < fps * Seconds; frame++)
        {
            double now = frame / fps;
            for (int next = schedule.Next(peers, now); next >= 0; next = schedule.Next(peers, now))
            {
                turns[next]++;
                schedule.Served(peers[next], now, Interval, true);
            }
        }

        return turns.Select(t => t / (double)Seconds).ToArray();
    }

    [TestCase(1)]
    [TestCase(5)]
    [TestCase(20)]
    public void Pace_DoesNotFallWithTheNumberOfPlayers(int players)
    {
        // the game itself: 5 turns a second with 5 players, 1.4 with 20
        Assert.That(TurnsPerSecond(players, 60d), Is.All.InRange(18d, 21d));
    }

    /// NET-36: what is left of the time counts for the next turn, so frames that do not fit into the pace cost no
    /// turns.
    [TestCase(22d)]
    [TestCase(30d)]
    [TestCase(45d)]
    public void Pace_StaysTheSame_WhenTheServerIsSlow(double fps)
    {
        Assert.That(TurnsPerSecond(3, fps), Is.All.InRange(18.5d, 21d));
    }

    [Test]
    public void Pace_IsAtMostTheFrameRate()
    {
        Assert.That(TurnsPerSecond(5, 10d), Is.All.InRange(9d, 10.1d));
    }

    [Test]
    public void Next_NobodyIsDue()
    {
        var schedule = new SendSchedule<string>();
        var peers = new List<string> { "a" };
        schedule.Served("a", 1d, Interval, true);
        Assert.That(schedule.Next(peers, 1.01d), Is.EqualTo(SendSchedule<string>.Nobody));
        Assert.That(schedule.Next(peers, 1.05d), Is.Zero);
        Assert.That(schedule.Next(new List<string>(), 9d), Is.EqualTo(SendSchedule<string>.Nobody));
    }

    [Test]
    public void Next_TheOneWhoWaitedLongestComesFirst()
    {
        var schedule = new SendSchedule<string>();
        schedule.Served("a", 1.02d, Interval, true);
        schedule.Served("b", 1d, Interval, true);
        schedule.Served("c", 1.01d, Interval, true);
        Assert.That(schedule.Next(new List<string> { "a", "b", "c" }, 5d), Is.EqualTo(1));
    }

    [Test]
    public void Served_AfterAPauseMissedTurnsAreNotMadeUpFor()
    {
        var schedule = new SendSchedule<string>();
        schedule.Served("a", 0d, Interval, true);
        double next = schedule.Served("a", 100d, Interval, true);
        Assert.That(next, Is.EqualTo(100d + Interval / 2d).Within(1e-9));
    }

    [Test]
    public void Hurry_ComesAtOnceButNeverTooOften()
    {
        var schedule = new SendSchedule<string>();
        var peers = new List<string> { "a" };
        schedule.Served("a", 1d, 0.2d, false);
        schedule.Hurry("a", 1.01d);
        Assert.That(schedule.Next(peers, 1.01d), Is.EqualTo(SendSchedule<string>.Nobody));
        Assert.That(schedule.Next(peers, 1d + SendSchedule<string>.LeastGap), Is.Zero);
        schedule.Served("a", 2d, 0.2d, true);
        Assert.That(schedule.Hurry("a", 2.1d), Is.EqualTo(2.1d));
    }

    [Test]
    public void IdleTurns_CountUntilSomethingIsSentOrUrgent()
    {
        var schedule = new SendSchedule<string>();
        schedule.Served("a", 0d, Interval, true);
        schedule.Served("a", 1d, Interval, false);
        Assert.That(schedule.IdleTurns("a", false), Is.EqualTo(2));
        Assert.That(schedule.IdleTurns("a", true), Is.Zero);
        schedule.Hurry("a", 2d);
        Assert.That(schedule.IdleTurns("a", false), Is.EqualTo(1));
    }

    [Test]
    public void KeepOnly_ForgetsWhoLeft()
    {
        var schedule = new SendSchedule<string>();
        schedule.Served("a", 0d, Interval, true);
        schedule.Served("b", 0d, Interval, true);
        Assert.That(schedule.KeepOnly(new List<string> { "b" }), Is.EqualTo(1));
        schedule.Clear();
        Assert.That(schedule.Count, Is.Zero);
    }
}
