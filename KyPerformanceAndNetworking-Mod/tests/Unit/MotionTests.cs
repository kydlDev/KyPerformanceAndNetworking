// MotionTests.cs - unit tests: figures of others move evenly over uneven lines (MOT-01 to MOT-03).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Motion.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class MotionTests
{
    private const double Frame = 1d / 144d;

    [TestCase(0.005d, true)]
    [TestCase(0.04d, true)]
    [TestCase(0.005d, false)]
    [TestCase(0.02d, false)]
    public void Walking_IsEven(double uneven, bool stamped)
    {
        Result result = Play(uneven, stamped, Straight, 30d);
        TestContext.Out.WriteLine(result.Text());
        Assert.That(result.Jumps, Is.Zero, "jumps over a metre");
        Assert.That(result.TooFast, Is.LessThan(stamped ? 0.002d : 0.05d), "frames faster than 1.3 times");
        Assert.That(result.Delay, Is.LessThanOrEqualTo(PlayClock.NearLimit + 0.001d));
    }

    [Test]
    public void Turning_FollowsTheRealWay()
    {
        Result result = Play(0.02d, true, Round, 30d);
        TestContext.Out.WriteLine(result.Text());
        Assert.That(result.Error, Is.LessThan(0.05d), "metres beside the real way");
        Assert.That(result.Jumps, Is.Zero);
    }

    [Test]
    public void StandingThenWalking_DoesNotSlideBefore()
    {
        Track<int> track = new();
        track.Add(0d, new Spot(0f, 0f, 0f), default, 0, 0.05d);
        track.Add(10d, new Spot(0.3f, 0f, 0f), new Spot(6f, 0f, 0f), 0, 0.05d);
        Assert.That(track.At(9.9d).Place.X, Is.Zero);
        Assert.That(track.At(9.99d).Place.X, Is.GreaterThan(0f));
    }

    [Test]
    public void WithoutNews_ItStopsSoon()
    {
        Track<int> track = new();
        track.Add(1d, new Spot(0f, 0f, 0f), new Spot(6f, 0f, 0f), 0, 0.05d);
        float after = track.At(2d).Place.X;
        Assert.That(after, Is.EqualTo(0.45f).Within(0.01f), "half the way it would have made in the time of the guess");
        Assert.That(track.At(9d).Place.X, Is.EqualTo(after));
        Assert.That(track.At(9d).Speed, Is.Zero);
    }

    [Test]
    public void OldMessages_AreNoNews()
    {
        Track<int> track = new();
        track.Add(2d, new Spot(2f, 0f, 0f), default, 2, 0.05d);
        track.Add(1d, new Spot(1f, 0f, 0f), default, 1, 0.05d);
        Assert.That(track.Count, Is.EqualTo(1));
        Assert.That(track.At(5d).Place.X, Is.EqualTo(2f));
    }

    [Test]
    public void SpeedsThatDoNotFit_MakeNoLoop()
    {
        Track<int> track = new();
        track.Add(0d, new Spot(0f, 0f, 0f), new Spot(40f, 0f, 0f), 0, 0.05d);
        track.Add(0.05d, new Spot(0f, 0f, 0f), new Spot(-40f, 0f, 0f), 0, 0.05d);
        Assert.That(Enumerable.Range(0, 20).Max(i => Math.Abs(track.At(i * 0.0025d).Place.X)), Is.LessThan(0.01f));
    }

    [Test]
    public void Approach_WalksASmallWay_JumpsALongOne()
    {
        var here = new Spot(0f, 0f, 0f);
        Spot near = Approach.Step(here, new Spot(2f, 0f, 0f), 4f, 0.01f, 6f);
        Assert.That(near.X, Is.EqualTo(0.062f).Within(0.001f));
        Assert.That(Approach.Step(here, new Spot(20f, 0f, 0f), 4f, 0.01f, 6f).X, Is.EqualTo(20f));
        Assert.That(Approach.Step(here, new Spot(0f, 13f, 0f), 4f, 0.01f, 30f).Y, Is.EqualTo(13f), "a high fall");
        Assert.That(Approach.JumpAt(0f), Is.LessThan(Approach.JumpAt(50f)));
    }

    [Test]
    public void SenderClock_TakesOutUnevenArrival_AndNoticesAnotherClock()
    {
        SenderClock clock = new();
        var random = new Random(3);
        clock.Map(100d, 5.03d);
        for (int i = 1; i < 200; i++)
        {
            double sent = i * 0.05d;
            double mapped = clock.Map(100d + sent, 5.03d + sent + random.NextDouble() * 0.1d);
            Assert.That(mapped, Is.EqualTo(5.03d + sent).Within(0.001d));
        }

        Assert.That(clock.Map(3d, 20d), Is.EqualTo(20d), "a restarted game");
    }

    [Test]
    public void LateActions_ComeInOrder_AndNeverTooLate()
    {
        LateActions<int> late = new();
        var done = new List<string>();
        late.Add(1, "swing", 10d, 0.15d);
        late.Add(1, "stop", 10.05d, 0.05d);
        late.Add(2, "jump", 10.05d, 0.02d);
        late.Add(3, "far", 10d, 9d);
        late.Do(10.08d, (who, name) => done.Add(name));
        Assert.That(done, Is.EqualTo(new[] { "jump" }), "another figure does not wait");
        late.Do(10.2d, (who, name) => done.Add(name));
        Assert.That(done, Is.EqualTo(new[] { "jump", "swing", "stop" }));
        late.Do(10.5d, (who, name) => done.Add(name));
        Assert.That(done.Last(), Is.EqualTo("far"));
        Assert.That(late.Count, Is.Zero);
    }

    private static Spot Straight(double time)
    {
        return new Spot((float)(time * 5d), 30f, 0f);
    }

    private static Spot Round(double time)
    {
        return new Spot((float)Math.Cos(time * 1.2d) * 5f, 30f, (float)Math.Sin(time * 1.2d) * 5f);
    }

    // a sender with 20 messages a second over a line that holds them up by up to "uneven" seconds, in order
    private static Result Play(double uneven, bool stamped, Func<double, Spot> way, double seconds)
    {
        var random = new Random(7);
        var line = new Queue<(double Arrives, double Stamp, Spot Place, Spot Speed)>();
        double last = 0d;
        for (double time = 0d; time < seconds; time += 0.05d)
        {
            last = Math.Max(last, time + 0.05d + random.NextDouble() * uneven);
            line.Enqueue((last, time + 1000d, way(time), (way(time + 0.001d) - way(time - 0.001d)) * 500f));
        }

        SenderClock sender = new();
        PlayClock play = new();
        Track<int> track = new();
        var result = new Result();
        Spot drawn = way(0d);
        for (double now = 0d; now < seconds; now += Frame)
        {
            while (line.Count > 0 && line.Peek().Arrives <= now)
            {
                (double _, double stamp, Spot place, Spot speed) = line.Dequeue();
                double sent = stamped ? sender.Map(stamp, now) : now;
                play.Arrived(sent, now, stamped);
                track.Add(sent, place, speed, 0, play.Gap);
            }

            if (track.Count > 0)
            {
                double shown = play.Advance(now, Frame, PlayClock.NearLimit);
                (Spot wanted, float speed, int _, int _, float _) = track.At(shown);
                Spot next = Approach.Step(drawn, wanted, speed, (float)Frame, 6f);
                result.Note(now, (next - drawn).Length / Frame, play.Delay, next, way);
                drawn = next;
            }
        }

        return result;
    }

    private sealed class Result
    {
        private int _fast;
        private int _frames;

        internal int Jumps { get; private set; }

        internal double Delay { get; private set; }

        internal double Error { get; private set; }

        internal double Slowest { get; private set; } = double.MaxValue;

        internal double Fastest { get; private set; }

        internal double TooFast => _fast / (double)_frames;

        internal string Text()
        {
            return $"{Slowest:0.00} to {Fastest:0.00} m/s, {TooFast:0.000} too fast, delay {Delay:0.000} s, " +
                   $"{Error:0.000} m beside the way";
        }

        // the first seconds are for learning the line
        internal void Note(double now, double speed, double delay, Spot place, Func<double, Spot> way)
        {
            if (now > 5d)
            {
                _frames++;
                double real = (way(now + 0.01d) - way(now)).Length / 0.01d;
                _fast += speed > real * 1.3d ? 1 : 0;
                Jumps += speed * Frame > 1d ? 1 : 0;
                Slowest = Math.Min(Slowest, speed);
                Fastest = Math.Max(Fastest, speed);
                Delay = Math.Max(Delay, delay);
                double beside = Enumerable.Range(0, 100).Min(i => (way(now - i * 0.004d) - place).Length);
                Error = Math.Max(Error, beside);
            }
        }
    }
}
