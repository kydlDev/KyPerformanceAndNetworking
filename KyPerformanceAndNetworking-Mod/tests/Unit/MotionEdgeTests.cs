// MotionEdgeTests.cs - unit tests: the movement of other players, with numbers that can be checked by hand (MOT-01 to
// 03).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Motion.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class MotionEdgeTests
{
    [Test]
    public void Approach_ByHand()
    {
        Assert.That(Approach.JumpAt(4f), Is.EqualTo(7f));
        Spot place = Approach.Step(new Spot(10f, 0f, 0f), new Spot(11f, 0f, 0f), 1f, 0.1f, 6f);
        Assert.That(place.X, Is.EqualTo(10.23f).Within(0.0001f));
        Assert.That(Approach.Step(default, new Spot(6f, 0f, 0f), 0f, 0.1f, 6f).X, Is.LessThan(6f));
    }

    [Test]
    public void LateActions_OfOnePlayer_KeepTheirOrder()
    {
        var actions = new LateActions<string>();
        var done = new List<string>();
        actions.Add("Ky", "first", 0d, 0.5d);
        actions.Add("Ky", "second", 0d, 0.1d);
        actions.Do(0.2d, (_, name) => done.Add(name));
        Assert.That(done, Is.Empty);
        actions.Do(0.5d, (_, name) => done.Add(name));
        Assert.That(done, Is.EqualTo(new[] { "first", "second" }));
        actions.Add("Ky", "third", 1d, 0d);
        actions.Clear();
        Assert.That(actions.Count, Is.Zero);
    }

    [TestCase(true, 0.05d)]
    [TestCase(false, 0.1d)]
    public void PlayClock_ByHand(bool stamped, double late)
    {
        var clock = new PlayClock();
        clock.Arrived(0d, 0d, stamped);
        Assert.That(clock.Gap, Is.EqualTo(0.05d));
        clock.Arrived(0.1d, 0.15d, stamped);
        Assert.That(clock.Gap, Is.EqualTo(0.06d).Within(1e-9d));
        double delay = 0.06d + late + 0.02d;
        Assert.That(clock.Advance(10d, 0.02d, 1d), Is.EqualTo(10d - delay).Within(1e-9d));
        Assert.That(clock.Delay, Is.EqualTo(delay).Within(1e-9d));
        Assert.That(clock.Advance(10.02d, 0.02d, 1d), Is.EqualTo(10.02d - delay).Within(1e-9d));

        // a hundredth behind: twice that per second is caught up
        Assert.That(clock.Advance(10.05d, 0.02d, 1d), Is.EqualTo(10.04d - delay + 0.0004d).Within(1e-9d));
    }

    [Test]
    public void PlayClock_AfterALongGap_LearnsNothing()
    {
        var clock = new PlayClock();
        clock.Arrived(0d, 0d, true);
        clock.Arrived(0.75d, 0.75d, true);
        Assert.That(clock.Gap, Is.EqualTo(0.05d));
        clock.Arrived(1.25d, 1.25d, true);
        Assert.That(clock.Gap, Is.EqualTo(0.095d).Within(1e-9d));
    }

    [Test]
    public void SenderClock_TwoSecondsLate_IsNoNewClock()
    {
        var clock = new SenderClock();
        clock.Map(0d, 0d);
        Assert.That(clock.Map(10d, 10d + SenderClock.NewClockSeconds), Is.EqualTo(10d));
    }

    [Test]
    public void Track_KeepsAsMuchAsItNeeds()
    {
        var track = new Track<int>();
        track.Add(0d, default, default, 0, 0.5d);
        track.Add(0d, default, default, 1, 0.5d);
        Assert.That(track.Count, Is.EqualTo(1));
        track.Add(1.5d, default, default, 2, 0.5d);
        Assert.That(track.Count, Is.EqualTo(2));
        track.Clear();
        Assert.That(track.Count, Is.Zero);
        for (int i = 0; i < 40; i++)
        {
            track.Add(i, default, default, i, 1d);
        }

        Assert.That(track.Count, Is.EqualTo(40));
        track.Add(40d, default, default, 40, 1d);
        Assert.That(track.Count, Is.EqualTo(40));
        Assert.That(track.At(0d).From, Is.EqualTo(1));
    }

    [Test]
    public void Track_DropsOldPlaces_ButKeepsTwo()
    {
        Track<int> two = Of((0d, 0f), (0.1d, 1f));
        two.At(5d);
        Assert.That(two.Count, Is.EqualTo(2));
        Track<int> three = Of((0d, 0f), (1d, 1f), (2d, 2f));
        three.At(2d);
        Assert.That(three.Count, Is.EqualTo(3));
        three.At(2.1d);
        Assert.That(three.Count, Is.EqualTo(2));
    }

    [Test]
    public void Track_At_BeforeBetweenAndAfter()
    {
        Track<int> track = Of((0d, 10f), (1d, 11f), (2d, 12f));
        Assert.That(track.At(-1d).Place.X, Is.EqualTo(10f));
        Assert.That(track.At(1d).From, Is.EqualTo(1));

        // a whole second between two places is a straight line
        (Spot place, float speed, int _, int _, float share) = track.At(0.25d);
        Assert.That(place.X, Is.EqualTo(10.25f).Within(0.0001f));
        Assert.That(speed, Is.EqualTo(1f));
        Assert.That(share, Is.EqualTo(0.25f));
        var guessed = new Track<int>();
        guessed.Add(5d, default, new Spot(1f, 0f, 0f), 0, 1d);
        Assert.That(guessed.At(5.05d).Place.X, Is.EqualTo(0.041667f).Within(0.00001f));
    }

    [TestCase(0f, 0f, true)]
    [TestCase(10f, 0f, false)]
    [TestCase(0f, 10f, false)]
    [TestCase(-3f, 0f, false)]
    [TestCase(0f, -3f, false)]
    public void Track_IsRound_OnlyWhenTheSpeedsFit(float leaves, float arrives, bool round)
    {
        var track = new Track<int>();
        track.Add(0d, default, new Spot(leaves, 0f, 0f), 0, 0.6d);
        track.Add(0.6d, new Spot(1f, 0f, 0f), new Spot(arrives, 0f, 0f), 0, 0.6d);
        Assert.That(track.At(0.15d).Place.X, Is.EqualTo(round ? 0.15625f : 0.25f).Within(0.0001f));
    }

    [Test]
    public void Track_AFastRunner_IsRoundToo()
    {
        var track = new Track<int>();
        track.Add(0d, default, default, 0, 0.6d);
        track.Add(0.6d, new Spot(10f, 0f, 0f), default, 0, 0.6d);
        Assert.That(track.At(0.15d).Place.X, Is.EqualTo(1.5625f).Within(0.0001f));
    }

    private static Track<int> Of(params (double Time, float X)[] places)
    {
        var track = new Track<int>();
        for (int i = 0; i < places.Length; i++)
        {
            track.Add(places[i].Time, new Spot(places[i].X, 0f, 0f), default, i, 1d);
        }

        return track;
    }
}
