// CreatureOwnerTests.cs - unit tests: who runs a creature, and how rarely it changes hands (OWN-01, 03, 09).

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CreatureOwnerTests
{
    private static PlayerPc Pc(long id, double delay, double distance = 10d, double penalty = 0d, bool silent = false,
        int runs = 5, bool canRun = true)
    {
        return new PlayerPc(id, delay, penalty, silent, runs, distance, canRun);
    }

    [Test]
    public void Best_IsTheOneOthersSeeEarliest()
    {
        PlayerPc[] players = new[] { Pc(1, 200d), Pc(2, 40d), Pc(3, 60d) };
        Assert.That(OwnerScore.Best(players).Id, Is.EqualTo(2));
    }

    [Test]
    public void Best_IsWhoStandsInTheFight_WhenOthersAreFar()
    {
        // the slow line is alone with it; for him it must run on his own PC
        PlayerPc[] players = new[] { Pc(1, 200d, 5d), Pc(2, 40d, 95d) };
        Assert.That(OwnerScore.Best(players).Id, Is.EqualTo(1));
    }

    [Test]
    public void Best_IsNeverSilentOrWithoutTheCreature()
    {
        PlayerPc[] players = new[] { Pc(1, 200d), Pc(2, 10d, silent: true), Pc(3, 10d, canRun: false) };
        Assert.That(OwnerScore.Best(players).Id, Is.EqualTo(1));
        Assert.That(OwnerScore.Best(new[] { Pc(2, 10d, silent: true) }).Id, Is.Zero);
    }

    [Test]
    public void Cost_RisesWithSlowFramesAndManyCreatures()
    {
        PlayerPc[] others = new[] { Pc(1, 50d), Pc(2, 50d) };
        double usual = OwnerScore.Cost(others[0], others);
        Assert.That(OwnerScore.Cost(Pc(1, 50d, penalty: 40d), others), Is.EqualTo(usual + 40d).Within(0.01));
        Assert.That(OwnerScore.Cost(Pc(1, 50d, runs: 30), others), Is.EqualTo(usual + 20d).Within(0.01));
    }

    [Test]
    public void Moves_NeedThreeLooksAndAClearGain()
    {
        var calm = new CalmMoves<int>();
        Assert.That(calm.Moves(7, 2, 60d, 0d), Is.False);
        Assert.That(calm.Moves(7, 2, 60d, 2d), Is.False);
        Assert.That(calm.Moves(7, 2, 40d, 4d), Is.False);
        Assert.That(calm.Moves(7, 2, 60d, 6d), Is.False);
        Assert.That(calm.Moves(7, 2, 60d, 8d), Is.False);
        Assert.That(calm.Moves(7, 2, 60d, 10d), Is.True);
    }

    [Test]
    public void Moves_BackNeedsTwiceTheGain_AndThePauseDoubles()
    {
        var calm = new CalmMoves<int>();
        Look(calm, 2, 60d, 0d);
        calm.Moved(7, 1, 4d);
        Assert.That(Look(calm, 1, 90d, 30d), Is.False);
        Assert.That(Look(calm, 1, 110d, 6d), Is.False);
        Assert.That(Look(calm, 1, 110d, 30d), Is.True);
        calm.Moved(7, 2, 34d);
        Assert.That(Look(calm, 3, 60d, 60d), Is.False);
        Assert.That(Look(calm, 3, 60d, 75d), Is.True);
    }

    [Test]
    public void Moves_AreRareWithTremblingDelays()
    {
        // the proof of OWN-03: two players with nearly equal, trembling delays, ten minutes, a look every two seconds
        var random = new Random(3);
        var calm = new CalmMoves<int>();
        long owner = 1;
        int moves = 0;
        for (double now = 0d; now < 600d; now += 2d)
        {
            PlayerPc[] players = new[] { Pc(1, 80d + random.Next(-40, 41)), Pc(2, 85d + random.Next(-40, 41)) };
            (long best, double cost) = OwnerScore.Best(players);
            double gain = OwnerScore.Cost(players.First(player => player.Id == owner), players) - cost;
            if (best != owner && calm.Moves(7, best, gain, now))
            {
                calm.Moved(7, owner, now);
                owner = best;
                moves++;
            }
        }

        Assert.That(moves, Is.LessThanOrEqualTo(1));
    }

    [Test]
    public void Health_MarksManyPauses_ButNotForEver()
    {
        var health = new PcHealth(0d);
        health.Report(30d, 20d, 9);
        Assert.That(health.Struggles, Is.False, "the first minute does not count");
        health.Report(70d, 20d, 3);
        Assert.That(health.Penalty(70d), Is.Zero);
        health.Report(80d, 20d, 3);
        Assert.That(health.Struggles, Is.True);
        Assert.That(health.Penalty(90d), Is.EqualTo(PcHealth.StruggleCosts));
        Assert.That(health.Penalty(141d), Is.Zero, "taking creatures away did not help");
        health.Report(300d, 20d, 0);
        Assert.That(health.Struggles, Is.True);
        health.Report(381d, 50d, 0);
        Assert.That(health.Struggles, Is.False);
        Assert.That(health.Penalty(381d), Is.EqualTo(17d));
    }

    [Test]
    public void Limits_AreAQuarterOfOneOwner_AndFourInAll()
    {
        var limits = new MoveLimits();
        Assert.That(Take(limits, 1, 8), Is.EqualTo(2));
        Assert.That(Take(limits, 2, 40), Is.EqualTo(2));
        limits.NextPass();
        Assert.That(Take(limits, 1, 5), Is.EqualTo(1));
        Assert.That(Take(limits, 3, 2), Is.EqualTo(1));
    }

    private static bool Look(CalmMoves<int> calm, long to, double gain, double from)
    {
        return Enumerable.Range(0, 3).Select(i => calm.Moves(7, to, gain, from + 2d * i)).ToList().Last();
    }

    private static int Take(MoveLimits limits, long owner, int runs)
    {
        int taken = 0;
        while (limits.Allows(owner, runs) && taken < 100)
        {
            limits.Count(owner);
            taken++;
        }

        return taken;
    }
}
