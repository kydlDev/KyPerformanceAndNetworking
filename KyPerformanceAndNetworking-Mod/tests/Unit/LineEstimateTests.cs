// LineEstimateTests.cs - unit tests: the window finds what a line carries, and others see the game's backlog (NET-03).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LineEstimateTests
{
    // what the game itself refuses to go beyond before it sends again, and what settings senders wait for
    private const int GameSendsBelow = SendRules.GameWindow - SendRules.LeastRoom;
    private const int SettingsSendersWaitFor = 10000;

    private static LineEstimate Grown(int readings)
    {
        var line = new LineEstimate { Sending = 1e9f };
        for (int i = 0; i < readings; i++)
        {
            line.Reported(int.MaxValue / 2);
            line.Read(i, 150, 1f, 0d);
        }

        return line;
    }

    [Test]
    public void Window_GrowsOnlyAfterTwoReadingsInARow()
    {
        Assert.That(Grown(1).Window, Is.EqualTo(SendRules.GameWindow));
        Assert.That(Grown(2).Window, Is.EqualTo(SendRules.GameWindow * 5 / 4));
        Assert.That(Grown(100).Window, Is.EqualTo(SendRules.LargestWindow));
    }

    [Test]
    public void Window_ALineThatCarriesNoMore_GetsNoLargerWindow()
    {
        var line = new LineEstimate { Sending = 30000f };
        for (int i = 0; i < 20; i++)
        {
            line.Reported(int.MaxValue / 2);
            line.Read(i, 100, 1f, 0d);
        }

        Assert.That(line.Window, Is.EqualTo(SendRules.GameWindow));
    }

    [Test]
    public void Window_NothingWaits_StaysAsItIs()
    {
        var line = new LineEstimate();
        for (int i = 0; i < 20; i++)
        {
            line.Reported(500);
            line.Read(i, 150, 1f, 0d);
        }

        Assert.That(line.Window, Is.EqualTo(SendRules.GameWindow));
    }

    [TestCase(300, 1f, 0d, TestName = "Window_ShrinksWhenTheDelayRises")]
    [TestCase(150, 0.8f, 0d, TestName = "Window_ShrinksWhenDataIsLost")]
    [TestCase(150, 1f, 80d, TestName = "Window_ShrinksWhenDataWaits")]
    public void Window_Shrinks(int ping, float quality, double queueMs)
    {
        LineEstimate line = Grown(8);
        int before = line.Window;
        line.Read(8.25d, ping, quality, queueMs);
        Assert.That(line.Window, Is.EqualTo(before));
        line.Read(8.5d, ping, quality, queueMs);
        Assert.That(line.Window, Is.EqualTo((int)(before * 0.75d)));
        for (int i = 0; i < 20; i++)
        {
            line.Read(9d + i, ping, quality, queueMs);
        }

        Assert.That(line.Window, Is.EqualTo(SendRules.GameWindow));
    }

    /// A line that carries a fixed number of bytes per second, 20 turns a second, always more to send.
    [TestCase(60000d, 100)]
    [TestCase(400000d, 100)]
    [TestCase(1500000d, 40)]
    [TestCase(400000d, 300)]
    public void Window_FillsALineWithoutALongQueue(double carries, int ping)
    {
        var line = new LineEstimate();
        const double Step = 0.05d;
        double real = Math.Min(carries, SendRules.GameRate);
        double queue = 0d;
        double sent = 0d;
        double waits = 0d;
        const int Steps = 2400;
        const int Settled = 1200;
        var onTheWay = new Queue<double>();
        double flying = 0d;

        // Steam tells a speed that follows within about a second
        double goingOut = 0d;
        for (int i = 0; i < Steps; i++)
        {
            double now = i * Step;
            double out1 = Math.Min(queue, real * Step);
            queue -= out1;
            goingOut += (out1 / Step - goingOut) * Step;
            onTheWay.Enqueue(out1);
            flying += out1;
            if (onTheWay.Count > ping / 50)
            {
                flying -= onTheWay.Dequeue();
            }

            // the game asks for the waiting bytes first, and that is when a new reading is taken
            double waitMs = queue / real * 1000d;
            if (line.IsDue(now))
            {
                line.Sending = (float)goingOut;
                line.Read(now, ping, 1f, SendRules.QueueMs((int)(queue + flying), ping));
            }

            while (line.Reported((int)(queue + flying)) <= GameSendsBelow)
            {
                queue += SendRules.GameWindow - line.Reported((int)(queue + flying));
            }

            sent += i >= Settled ? out1 : 0d;
            waits += i >= Settled ? waitMs : 0d;
        }

        double carried = sent / ((Steps - Settled) * Step);
        double game = Math.Min(real, SendRules.GameWindow / (ping / 1000d + Step));
        TestContext.WriteLine($"{carries:0} B/s, {ping} ms: carried {carried:0}, the game about {game:0}, mean wait " +
                              $"{waits / (Steps - Settled):0} ms, window {line.Window}");
        Assert.That(carried, Is.GreaterThan(real * 0.9d));
        Assert.That(waits / (Steps - Settled), Is.LessThan(120d));
    }

    [Test]
    public void LowestPing_IsKeptForTwoPeriods()
    {
        var line = new LineEstimate();
        line.Read(0d, 50, 1f, 0d);
        line.Read(31d, 120, 1f, 0d);
        Assert.That(line.LowestPing, Is.EqualTo(50));
        line.Read(62d, 120, 1f, 0d);
        Assert.That(line.LowestPing, Is.EqualTo(120));
    }

    [Test]
    public void IsDue_FourTimesASecond()
    {
        var line = new LineEstimate();
        Assert.That(line.IsDue(0d), Is.True);
        line.Read(0d, 50, 1f, 0d);
        Assert.That(line.IsDue(0.2d), Is.False);
        Assert.That(line.IsDue(0.25d), Is.True);
    }

    [Test]
    public void Reported_TheGamesOwnRuleFillsTheLargerWindow_AndNobodyWaitsForEver()
    {
        LineEstimate line = Grown(100);
        int real = 0;
        while (line.Reported(real) <= GameSendsBelow)
        {
            real += SendRules.GameWindow - line.Reported(real);
        }

        Assert.That(real, Is.EqualTo(line.Window).Within(SendRules.LeastRoom));
        Assert.That(line.Reported(real - SendRules.LeastRoom), Is.LessThan(SettingsSendersWaitFor));
        Assert.That(line.Reported(0), Is.Zero);
    }

    [Test]
    public void Reported_WithTheGamesWindow_IsTheTruth()
    {
        Assert.That(new LineEstimate().Reported(7000), Is.EqualTo(7000));
    }
}
