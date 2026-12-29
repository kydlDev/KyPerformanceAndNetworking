// WriteLessTests.cs - unit tests: less is written, and nobody can tell the difference (NET-07, NET-08).

using System;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WriteLessTests
{
    private static readonly byte[] Bytes = { 1, 2, 3 };

    [Test]
    public void EncodedRecords_OnlyTheSameRevisionCounts()
    {
        var kept = new EncodedRecords<string>();
        kept.Keep("wall", 7u, Bytes, 0d);
        Assert.That(kept.TryGet("wall", 7u, 1d, out byte[] bytes), Is.True);
        Assert.That(bytes, Is.SameAs(Bytes));
        Assert.That(kept.TryGet("wall", 8u, 1d, out _), Is.False);
        Assert.That(kept.TryGet("tree", 7u, 1d, out _), Is.False);
    }

    [Test]
    public void EncodedRecords_WhatIsUsedStays_TheRestGoes()
    {
        var kept = new EncodedRecords<string>();
        kept.Keep("used", 1u, Bytes, 0d);
        kept.Keep("idle", 1u, Bytes, 0d);
        for (double now = 1d; now < 20d; now += 1d)
        {
            Assert.That(kept.TryGet("used", 1u, now, out _), Is.True, $"after {now} s");
        }

        Assert.That(kept.TryGet("idle", 1u, 20d, out _), Is.False);
        Assert.That(kept.Count, Is.LessThanOrEqualTo(2));
    }

    [Test]
    public void EncodedRecords_NeverGrowsBeyondItsLimit()
    {
        var kept = new EncodedRecords<int>();
        byte[] large = new byte[EncodedRecords<int>.MostBytes / 4];
        for (int i = 0; i < 10; i++)
        {
            kept.Keep(i, 1u, large, 0d);
        }

        Assert.That(kept.Count, Is.EqualTo(4));
    }

    [TestCase(0.05d, 0.02f, 0.1f, false)]
    [TestCase(0.2d, 0.02f, 0.1f, true)]
    [TestCase(0.05d, 0.6f, 0.1f, true, TestName = "Loose_AJumpIsToldAtOnce")]
    [TestCase(0.05d, 0.02f, 2f, true, TestName = "Loose_APushIsToldAtOnce")]
    public void Loose(double seconds, float moved, float faster, bool expected)
    {
        Assert.That(QuietRules.TellsLoose(seconds, moved, faster), Is.EqualTo(expected));
    }

    [TestCase(false, 0.01f, 0.5f, 0.05f, 0f, false, TestName = "Creature_TremblingWaits")]
    [TestCase(true, 0.01f, 0.5f, 0.05f, 0f, true, TestName = "Creature_AFightNeverWaits")]
    [TestCase(false, 0.04f, 0f, 0f, 0f, true)]
    [TestCase(false, 0f, 2f, 0f, 0f, true)]
    [TestCase(false, 0f, 0f, 0.5f, 0f, true)]
    [TestCase(false, 0f, 0f, 0f, 3f, true, TestName = "Creature_ThatItStoppedIsTold")]
    public void Creature(bool busy, float moved, float turned, float speed, float told, bool expected)
    {
        Assert.That(QuietRules.TellsCreature(busy, moved, turned, speed, told), Is.EqualTo(expected));
    }

    [TestCase(3f, 0.05f, 3f, false)]
    [TestCase(3f, 0.2f, 2.8f, true)]
    [TestCase(0.05f, 0.05f, 0.06f, true, TestName = "Speed_StandingStillIsStored")]
    [TestCase(0.05f, 0.05f, 0f, false, TestName = "Speed_TremblingIsNot")]
    public void Speed(float speed, float change, float told, bool expected)
    {
        Assert.That(QuietRules.TellsSpeed(speed, change, told), Is.EqualTo(expected));
    }

    private static double Seconds(long from, long until)
    {
        return Math.Max(0d, TimeSpan.FromTicks(until - from).TotalSeconds);
    }

    private static double Burnt(bool burns, double seconds, double perFuel)
    {
        return burns ? seconds / perFuel : 0d;
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void SlowBurn_UsesExactlyAsMuchFuelAsTheGame(int seed)
    {
        const double PerFuel = 300d;
        var random = new Random(seed);
        var burn = new SlowBurn();
        double gameFuel = 5d;
        double fuel = 5d;
        long storedAt = 0L;
        int stores = 0;
        int looks = 0;
        bool lit = true;
        while (gameFuel > 0d && looks < 5000)
        {
            long now = looks * TimeSpan.TicksPerSecond * 2L;
            looks++;
            lit = random.Next(40) == 0 ? !lit : lit;
            bool burns = lit && fuel > 0d;
            gameFuel = Math.Max(0d, gameFuel - Burnt(lit && now > 0L, 2d, PerFuel));
            SlowBurnStep step = burn.Look(now, burns, Seconds(storedAt, now), fuel, PerFuel);
            if (step == SlowBurnStep.Settle)
            {
                fuel -= Burnt(burn.Before, Seconds(storedAt, burn.BeforeAt), PerFuel);
                storedAt = burn.BeforeAt;
            }

            if (step != SlowBurnStep.Wait)
            {
                stores++;
                fuel = Math.Max(0d, fuel - Burnt(burns, Seconds(storedAt, now), PerFuel));
                storedAt = now;
                Assert.That(fuel, Is.EqualTo(gameFuel).Within(1e-6), $"look {looks}, {step}");
            }
        }

        TestContext.Out.WriteLine($"looks {looks}, stored {stores} times");
        Assert.That(fuel, Is.EqualTo(gameFuel).Within(1e-6));
        Assert.That(stores, Is.LessThan(looks / 5));
    }
}
