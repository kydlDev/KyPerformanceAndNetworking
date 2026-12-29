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
        var line = new LineEstimate { Sending = 1e9f, Largest = SendRules.LargestWindow };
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
    public void Window_WithoutALargerBufferOfSteam_StaysBelowWhatSteamTakes()
    {
        var line = new LineEstimate { Sending = 1e9f };
        for (int i = 0; i < 100; i++)
        {
            line.Reported(int.MaxValue / 2);
            line.Read(i, 150, 1f, 0d);
        }

        Assert.That(line.Window, Is.EqualTo(SendRules.SteamWindow));
        Assert.That(SendRules.SteamBuffer, Is.GreaterThan(SendRules.LargestWindow));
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
    public void Window_AShortLineThatIsEmptyAgainBeforeEachTurn_GrowsFast()
    {
        // on the same PC the delay is 0 ms: the ten kilobytes of the game never came to the speed that allowed more
        var line = new LineEstimate { Sending = 110000f };
        for (int i = 0; i < 8; i++)
        {
            line.Reported(0);
            line.WasFull();
            line.Read(i * 0.25d, 0, 1f, 0d);
        }

        Assert.That(line.Window, Is.EqualTo(SendRules.GameWindow * 16));
    }

    [Test]
    public void Hurry_BeginsLarge_ButNotOnALineInTrouble()
    {
        var line = new LineEstimate();
        line.Hurry();
        Assert.That(line.Window, Is.EqualTo(SendRules.ArrivalWindow));
        Assert.That(Grown(100).Window, Is.EqualTo(SendRules.LargestWindow));
        var bad = new LineEstimate();
        bad.Read(0d, 100, 0.5f, 0d);
        bad.Hurry();
        Assert.That(bad.Window, Is.EqualTo(SendRules.GameWindow));
    }

    [Test]
    public void Reported_ALargerPacket_OnlyWhileTheWindowHasRoomForIt()
    {
        const int Extra = SendRules.ArrivalPacket - SendRules.GameWindow;
        var line = new LineEstimate();
        Assert.That(line.Reported(0, Extra), Is.Zero, "the game's own window has room for its own packet");
        line.Hurry();
        Assert.That(line.Reported(0, Extra), Is.EqualTo(-Extra));
        Assert.That(line.Reported(SendRules.ArrivalWindow, Extra), Is.EqualTo(SendRules.GameWindow));
        Assert.That(line.Reported(0), Is.Zero, "for everybody else nothing is below zero");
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

    [Test]
    public void Window_ADelayThatStaysHighShrinksIt_AShortOneDoesNot()
    {
        LineEstimate line = Grown(8);
        int before = line.Window;
        for (int i = 0; i < 12; i++)
        {
            line.Read(8.25d + i * 0.25d, i % 3 == 0 ? 150 : 400, 1f, 20d);
        }

        Assert.That(line.Window, Is.EqualTo(before), "up and down");
        for (int i = 0; i < 6; i++)
        {
            line.Read(12d + i * 0.25d, 400, 1f, 20d);
        }

        Assert.That(line.Window, Is.LessThan(before * 0.8d), "stays high");
    }

    /// A line with a narrow place somewhere on its way, 20 turns a second, and always more to send. Data waits first in
    /// this PC, which sends as fast as it was told to, and then before the narrow place, which is seen as more delay.
    [TestCase(60000d, 100)]
    [TestCase(400000d, 100)]
    [TestCase(1500000d, 40)]
    [TestCase(1500000d, 10)]
    [TestCase(300000d, 10)]
    [TestCase(400000d, 300)]
    [TestCase(1500000d, 150)]
    public void Window_FillsALineWithoutALongQueue(double carries, int ping)
    {
        (double game, double gameWait) = Simulate(carries, ping, false);
        (double ours, double ourWait) = Simulate(carries, ping, true);
        TestContext.Out.WriteLine($"{carries:0} B/s, {ping} ms: the game {game:0} B/s waiting {gameWait:0} ms, ours " +
                                  $"{ours:0} B/s waiting {ourWait:0} ms");
        Assert.That(ours, Is.GreaterThan(carries * 0.8d));
        Assert.That(ourWait, Is.LessThan(Math.Max(75d, gameWait * 1.1d)));
    }

    private static (double Carried, double Wait) Simulate(double carries, int ping, bool ours)
    {
        const double Step = 0.01d;
        const int TurnEvery = 5;
        const int Steps = 12000;
        const int Settled = 6000;
        const double Share = 1e7d;
        var line = new LineEstimate();
        var onTheWay = new Queue<double>();
        double here = 0d;
        double narrow = 0d;
        double flying = 0d;
        double sending = 0d;
        double rate = SendRules.GameRate;
        double arrived = 0d;
        double waits = 0d;
        for (int i = 0; i < Steps; i++)
        {
            double leaves = Math.Min(here, rate * Step);
            here -= leaves;
            narrow += leaves;
            double through = Math.Min(narrow, carries * Step);
            narrow -= through;
            flying += through;
            onTheWay.Enqueue(through);
            if (onTheWay.Count > ping / 10)
            {
                flying -= onTheWay.Dequeue();
            }

            // Steam tells a speed that follows within about a second
            sending += (leaves / Step - sending) * Step;
            double waitMs = (here / rate + narrow / carries) * 1000d;
            if (i % TurnEvery == 0)
            {
                // the game asks for the waiting bytes first, and that is when a new reading is taken
                if (ours && line.IsDue(i * Step))
                {
                    line.Sending = (float)sending;
                    line.Read(i * Step, ping + (int)(narrow / carries * 1000d), 1f, here / rate * 1000d);
                    rate = SendRules.Rate(line.Window, line.LowestPing, sending, line.Trouble, Share);
                }

                while (line.Reported((int)(here + narrow + flying)) <= GameSendsBelow)
                {
                    here += SendRules.GameWindow - line.Reported((int)(here + narrow + flying));
                }
            }

            if (i >= Settled)
            {
                arrived += through;
                waits += waitMs;
            }
        }

        return (arrived / ((Steps - Settled) * Step), waits / (Steps - Settled));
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
