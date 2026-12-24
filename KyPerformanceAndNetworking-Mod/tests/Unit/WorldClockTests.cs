// WorldClockTests.cs - unit tests: the world clock follows the server smoothly and loses no time (NET-21).

using System;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WorldClockTests
{
    [TestCase(0.4d)]
    [TestCase(-0.4d)]
    [TestCase(-1d)]
    public void Step_ASmallDifferenceIsGoneAndTheClockNeverGoesBack(double difference)
    {
        var ease = new ClockEase();
        double own = 100d;
        own += ease.Heard(own + difference, own);
        Assert.That(own, Is.EqualTo(100d), "no jump");
        double server = 100d + difference;
        for (int i = 0; i < 500; i++)
        {
            double step = 0.02d + ease.Step(0.02d);
            Assert.That(step, Is.GreaterThanOrEqualTo(0.01d - 1e-9), "at least half speed");
            own += step;
            server += 0.02d;
        }

        Assert.That(own, Is.EqualTo(server).Within(0.01d));
    }

    [Test]
    public void Heard_ALargeDifferenceCountsAtOnce()
    {
        var ease = new ClockEase();
        Assert.That(ease.Heard(500d, 100d), Is.EqualTo(400d));
        Assert.That(ease.Step(0.02d), Is.Zero);
    }

    [TestCase(0.016d, 0.016d, 1d, 0d)]
    [TestCase(0.9d, 0.333d, 1d, 0.567d)]
    [TestCase(0.9d, 0d, 0d, 0d)]
    [TestCase(0.9d, 0.2d, 0.5d, 0d)]
    [TestCase(7200d, 0.333d, 1d, 0d)]
    public void Of_OnlyWhatTheEngineLeftOut(double real, double counted, double scale, double lost)
    {
        Assert.That(Math.Round(LostTime.Of(real, counted, scale), 6), Is.EqualTo(lost).Within(1e-6));
    }
}
