// WaveAndMistTests.cs - unit tests of the wave clock under boats and of the pace of mist (FIX-19, FIX-28).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WaveAndMistTests
{
    private const double PhysicsStep = 0.02d;

    // the water rises evenly by one metre a second; the game's own way is too fast when frames are slow
    [TestCase(10)]
    [TestCase(20)]
    [TestCase(60)]
    [TestCase(144)]
    public void Take_MeasuresTheRealSpeed_AtAnyFrameRate(int framesPerSecond)
    {
        var clock = new WaveClock();
        double fastest = 0d, lastTime = 0d, lastDepth = 0d;
        int measured = 0;
        for (int step = 1; step <= 500; step++)
        {
            double time = 100d + step * PhysicsStep;
            int frame = (int)(time * framesPerSecond);
            double waves = (double)frame / framesPerSecond;
            WaveStep answer = clock.Take(frame, time, waves);
            if (answer == WaveStep.Measure)
            {
                fastest = Math.Max(fastest, (waves - lastDepth) / (time - lastTime));
                measured++;
            }

            if (answer != WaveStep.Wait)
            {
                (lastTime, lastDepth) = (time, waves);
            }
        }

        Assert.That(measured, Is.GreaterThan(80));
        Assert.That(fastest, Is.LessThan(2.1d), "the game shows damage from 2.5 metres a second on");
    }

    [Test]
    public void Take_WhenTheServerCorrectsTheClock_BeginsAgain()
    {
        var clock = new WaveClock();
        clock.Take(1, 10d, 500d);
        Assert.That(clock.Take(2, 10.02d, 500.02d), Is.EqualTo(WaveStep.Measure));
        Assert.That(clock.Take(3, 10.04d, 500.4d), Is.EqualTo(WaveStep.Restart), "jump forward");
        Assert.That(clock.Take(4, 10.06d, 500.1d), Is.EqualTo(WaveStep.Restart), "jump back");
        Assert.That(clock.Take(5, 10.08d, 500.12d), Is.EqualTo(WaveStep.Measure));
    }

    [Test]
    public void Take_SecondBoatInTheSameStep_GetsTheSameAnswer_AndTheNextStepWaits()
    {
        var clock = new WaveClock();
        clock.Take(1, 10d, 500d);
        Assert.That(clock.Take(2, 10.1d, 500.1d), Is.EqualTo(WaveStep.Measure));
        Assert.That(clock.Take(2, 10.1d, 500.1d), Is.EqualTo(WaveStep.Measure));
        Assert.That(clock.Take(2, 10.12d, 500.1d), Is.EqualTo(WaveStep.Wait));
    }

    [Test]
    public void Take_AtFirstAfterAPauseAndAfterClear_BeginsAgain()
    {
        var clock = new WaveClock();
        Assert.That(clock.Take(1, 10d, 500d), Is.EqualTo(WaveStep.Restart));
        Assert.That(clock.Take(2, 15d, 505d), Is.EqualTo(WaveStep.Restart));
        clock.Clear();
        Assert.That(clock.Take(3, 15.02d, 505.02d), Is.EqualTo(WaveStep.Restart));
    }

    [TestCase(30)]
    [TestCase(40)]
    [TestCase(60)]
    [TestCase(144)]
    [TestCase(240)]
    public void Mist_IsTheSame_AtAnyFrameRate(int framesPerSecond)
    {
        Assert.That(Clouds(framesPerSecond, 0.05f), Is.EqualTo(Clouds(60, 0.05f)).Within(3));
    }

    [Test]
    public void Mist_OnAVerySlowPc_MakesNoMoreWorkThanTwoLooksPerFrame()
    {
        var pace = new MistPace();
        pace.Looks(1, 10d);
        Assert.That(pace.Looks(2, 11d), Is.EqualTo(MistPace.MostPerFrame));
        Assert.That(pace.Looks(2, 11d), Is.EqualTo(MistPace.MostPerFrame), "every source of one frame looks as often");
        Assert.That(pace.Looks(3, 11.001d), Is.Zero, "the lost time is not made up later");
        pace.Clear();
        Assert.That(pace.Looks(4, 0d), Is.EqualTo(1));
    }

    [TestCase(20, 80)]
    [TestCase(50, 200)]
    [TestCase(60, 200)]
    [TestCase(144, 200)]
    [TestCase(240, 200)]
    public void TooMuch_LeavesTenRoundsASecond_AndNeverMoreThanTheGame(int framesPerSecond, int expected)
    {
        const float step = 0.02f;
        float timer = 0f;
        int rounds = 0;
        for (int frame = 0; frame < 20 * framesPerSecond; frame++)
        {
            timer += step - MistPace.TooMuch(step, 1f / framesPerSecond);
            if (timer >= 0.1f)
            {
                timer -= 0.1f;
                rounds++;
            }
        }

        Assert.That(rounds, Is.EqualTo(expected).Within(2));
    }

    private static int Clouds(int framesPerSecond, float pause)
    {
        var pace = new MistPace();
        float timer = 0f;
        int clouds = 0;
        for (int frame = 0; frame < 20 * framesPerSecond; frame++)
        {
            for (int look = pace.Looks(frame, (double)frame / framesPerSecond); look > 0; look--)
            {
                clouds += MistPace.Ready(ref timer, pause) ? 1 : 0;
            }
        }

        return clouds;
    }
}
