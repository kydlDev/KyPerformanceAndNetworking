// FastLaneTests.cs - unit tests of the fast lane: which state is newer, and small numbers (NET-12, MOT-09).

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FastLaneTests
{
    private static readonly (ushort, uint) Record = (3, 100);

    [Test]
    public void Take_OnlyWhatIsNewerThanTheRecordAndTheLane()
    {
        var states = new FastStates<int, string>();
        Assert.That(states.Take(1, (3, 100), Record, "same as the record", 0d), Is.False);
        Assert.That(states.Take(1, (3, 105), Record, "news", 0d), Is.True);
        Assert.That(states.Take(1, (3, 104), Record, "late", 0d), Is.False);
        Assert.That(states.Take(1, (3, 105), Record, "twice", 0d), Is.False);
        Assert.That(states.All.Single().Value.Value, Is.EqualTo("news"));
    }

    [Test]
    public void Take_AfterTheOwnerChanged_TheOldOnesStatesCountNoMore()
    {
        var states = new FastStates<int, string>();
        states.Take(1, (3, 900), Record, "old owner", 0d);
        Assert.That(states.Take(1, (3, 901), (4, 901), "old owner, late", 0d), Is.False);
        Assert.That(states.Take(1, (4, 905), (4, 901), "new owner", 0d), Is.True);
        Assert.That(FastStates<int, string>.IsAhead(states.All.Single().Value, 3, 0), Is.False);
    }

    [Test]
    public void IsAhead_UntilTheNormalRecordArrives()
    {
        var states = new FastStates<int, string>();
        states.Take(1, (3, 105), Record, "news", 0d);
        FastStates<int, string>.Entry entry = states.All.Single().Value;
        Assert.That(FastStates<int, string>.IsAhead(entry, 3, 104), Is.True);
        Assert.That(FastStates<int, string>.IsAhead(entry, 3, 105), Is.False);
        states.Clean(1d);
        Assert.That(states.All.Count(), Is.EqualTo(1));
        states.Clean(2d);
        Assert.That(states.All, Is.Empty);
    }

    [Test]
    public void Take_InAnyOrderWithLossAndDoubles_EndsWithTheNewestThatArrived()
    {
        var random = new Random(5);
        for (int run = 0; run < 200; run++)
        {
            uint[] arrived = Enumerable.Range(101, 40).Select(number => (uint)number)
                .Where(_ => random.NextDouble() > 0.3d).SelectMany(number => new[] { number, number })
                .OrderBy(_ => random.Next()).Append(101u).ToArray();
            var states = new FastStates<int, uint>();
            foreach (uint number in arrived)
            {
                states.Take(1, (3, number), Record, number, 0d);
            }

            Assert.That(states.All.Single().Value.Value, Is.EqualTo(arrived.Max()));
        }
    }

    [TestCase(0f)]
    [TestCase(359.99f)]
    [TestCase(-90f)]
    [TestCase(725f)]
    [TestCase(360f)]
    public void Angle_ComesBackNearlyTheSame(float degrees)
    {
        double apart = Math.Abs(SmallNumbers.Angle(SmallNumbers.Angle(degrees)) - degrees) % 360d;
        Assert.That(Math.Min(apart, 360d - apart), Is.LessThan(0.01d));
    }

    [TestCase(0f, 0f)]
    [TestCase(-7.123f, -7.12f)]
    [TestCase(20f, 20f)]
    [TestCase(5000f, 327.67f)]
    [TestCase(-5000f, -327.68f)]
    [TestCase(float.NaN, 0f)]
    public void Speed_ComesBackNearlyTheSame_AndNeverTurnsAround(float speed, float expected)
    {
        Assert.That(SmallNumbers.Speed(SmallNumbers.Speed(speed)), Is.EqualTo(expected).Within(0.006f));
    }

    [Test]
    public void Angle_OfNoNumber_IsZero()
    {
        Assert.That(SmallNumbers.Angle(float.NaN), Is.Zero);
    }
}
