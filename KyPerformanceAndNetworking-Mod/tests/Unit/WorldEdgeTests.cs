// WorldEdgeTests.cs - unit tests: buildings, creatures, figures, movement and stations, exactly at the limits of their
// rules.

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using KyPerformanceAndNetworking.Features.Figures.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Domain;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using KyPerformanceAndNetworking.Features.MassActions.Domain;
using KyPerformanceAndNetworking.Features.Movement.Domain;
using KyPerformanceAndNetworking.Features.Stations.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WorldEdgeTests
{
    [Test]
    public void Flicker_AtItsLimits()
    {
        Assert.That(FlickerPace.Pause(15f), Is.EqualTo(1f / 15f));
        Assert.That(FlickerPace.Pause(30f), Is.EqualTo(1f / 8f));
    }

    [Test]
    public void LookMemory_BeginsAgainWhenItIsFull()
    {
        const int most = 400000;
        var memory = new LookMemory();
        for (int i = 0; i < most; i++)
        {
            memory.IsNew(i, 1f, 0f);
        }

        Assert.That(memory.Count, Is.EqualTo(most));
        Assert.That(memory.IsNew(most, 1f, 0f), Is.True);
        Assert.That(memory.Count, Is.EqualTo(1));
    }

    [Test]
    public void SnowNotes_AtTheirLimits()
    {
        var notes = new SnowNotes<string>();
        Assert.That(notes.MustStore("full", 0.99f, SnowNotes<string>.Full), Is.True);
        Assert.That(notes.MustStore("equal", 0.5f, 0.5f), Is.False);
        Assert.That(notes.MustStore("step", 0f, SnowNotes<string>.Step), Is.True);
        Assert.That(notes.MustStore("less", 0.5f, 0.505f), Is.False);
        Assert.That(notes.Read("less", 0.5f), Is.EqualTo(0.505f));
        notes.Clear();
        Assert.That(notes.Count, Is.Zero);
    }

    [Test]
    public void MoveLimits_AFewCreatures_MayAllGo()
    {
        Assert.That(new MoveLimits().Allows(1L, MoveLimits.Kept), Is.True);
    }

    [Test]
    public void OwnerScore_ByHand()
    {
        var owner = new PlayerPc(1L, 40d, 5d, false, OwnerScore.FreeCreatures + 5, 200d, true);
        var near = new PlayerPc(2L, 20d, 0d, false, 0, 10d, true);
        var middle = new PlayerPc(3L, 60d, 0d, false, 0, 65d, true);
        var tooFar = new PlayerPc(4L, 1000d, 0d, false, 0, OwnerScore.Far, true);

        // the nearest counts twice, the one in the middle 0.625 times: (2 x 30 + 0.625 x 50) / 2.625, then 5 for his PC
        // and 5 x 2 for creatures
        Assert.That(OwnerScore.Cost(owner, new[] { near, middle, tooFar }), Is.EqualTo(49.7619d).Within(0.0001d));
        var silent = new PlayerPc(1L, 40d, 5d, true, 0, 200d, true);
        Assert.That(OwnerScore.Cost(silent, new[] { tooFar }), Is.EqualTo(OwnerScore.SilentCosts + 5d));
    }

    [Test]
    public void PcHealth_AtItsLimits()
    {
        var fresh = new PcHealth(0d);
        fresh.Report(PcHealth.Joining, 33d, PcHealth.ManyPauses);
        Assert.That(fresh.Struggles, Is.False);
        var health = new PcHealth(0d);
        health.Report(100d, 33d, 3);
        health.Report(160d, 33d, 3);
        Assert.That(health.Struggles, Is.True);
        health.Report(170d, 33d, 6);
        Assert.That(health.Penalty(160d + PcHealth.GiveUpSeconds - 1d), Is.EqualTo(PcHealth.StruggleCosts));
        Assert.That(health.Penalty(160d + PcHealth.GiveUpSeconds), Is.Zero);
    }

    [Test]
    public void PingGaps_AtTheirLimits()
    {
        var gaps = new PingGaps();
        gaps.See(1L, PingGaps.LongGap, 0.1d);
        gaps.See(1L, 0.1d, 0.1d);
        gaps.See(1L, 2d, 0.1d);
        gaps.See(1L, 0.1d, PingGaps.OwnFrame);
        Assert.That(gaps.Take(1L), Is.Zero);
        gaps.See(1L, 2d, 0.1d);
        gaps.See(1L, 0.1d, 0.1d);
        gaps.Clear();
        Assert.That(gaps.Take(1L), Is.Zero);
    }

    [Test]
    public void PathTurns_AtTheirLimits()
    {
        var turns = new PathTurns();
        for (int i = 0; i < PathTurns.Most; i++)
        {
            Assert.That(turns.Waits(1, false, true, 5.5d, 0f), Is.False);
        }

        Assert.That(turns.Waits(1, false, true, 5d, 0f), Is.True);
        Assert.That(turns.Waits(1, false, true, 1.5d, 1f), Is.True);
        Assert.That(turns.Waits(1, false, true, 5d + PathTurns.LongestWait, 0f), Is.False);
    }

    [Test]
    public void AnimationPace_AtItsLimits()
    {
        Assert.That(AnimationPace.Of(Pace.Full, 16, 22f), Is.EqualTo(Pace.Medium));
        Assert.That(AnimationPace.Of(Pace.Medium, AnimationPace.AlwaysFull, 18f), Is.EqualTo(Pace.Medium));
        Assert.That(AnimationPace.Of(Pace.Medium, 0, 30f), Is.EqualTo(Pace.Full));
        Assert.That(AnimationPace.Of(Pace.Medium, 50, 50f), Is.EqualTo(Pace.Medium));
        Assert.That(AnimationPace.Of(Pace.Medium, 50, 55f), Is.EqualTo(Pace.Medium));
        Assert.That(AnimationPace.Of(Pace.Low, 50, 48f), Is.EqualTo(Pace.Medium));
        Assert.That(AnimationPace.Due(Pace.Low, 0.07f), Is.False);
        Assert.That(AnimationPace.Due(Pace.Medium, 0.07f), Is.True);
        Assert.That(AnimationPace.Due(Pace.Medium, 0.05f), Is.True);
    }

    [Test]
    public void Doors_AtTheirLimits()
    {
        Assert.That(DoorRest.StandsStill(false, true, true, 0.02f, 0f), Is.True);
        Assert.That(DoorRest.StandsStill(false, true, false, 1f, 1.1f), Is.True);
    }

    [Test]
    public void RealTime_AtItsLimits()
    {
        var step = new RealTimeStep();
        Assert.That(step.Take(5d, 0.02f), Is.EqualTo(0.02f));
        Assert.That(step.Take(5d, 0.02f), Is.Zero);
        Assert.That(step.Take(5d + RealTimeStep.LongestSeconds, 0.02f), Is.EqualTo(1f));
    }

    [Test]
    public void Tail_MoreThanTheWholeWay_StaysAsItIs()
    {
        Assert.That(TailRules.PartOfWay(2f, 0.02f), Is.EqualTo(2f));
    }

    [Test]
    public void Waves_TheVeryFirstFrame_AndTheLongestStep()
    {
        var clock = new WaveClock();
        Assert.That(clock.Take(0, 0d, 0d), Is.EqualTo(WaveStep.Restart));
        Assert.That(clock.Take(1, WaveClock.LongestStep, WaveClock.LongestStep), Is.EqualTo(WaveStep.Measure));
        Assert.That(clock.Take(2, WaveClock.LongestStep, WaveClock.LongestStep), Is.EqualTo(WaveStep.Restart));
    }

    [Test]
    public void Gameplay_AtItsLimits()
    {
        Assert.That(GroundReach.Limit(100f, 0f, 16.005f, GroundReach.Usual), Is.EqualTo(16.005f));
        Assert.That(PileRules.Fits(0, 1, 1), Is.False);
        var left = new Dictionary<string, string> { ["one"] = "1", ["two"] = "2" };
        var right = new Dictionary<string, string> { ["one"] = "1", ["two"] = "3" };
        Assert.That(PileRules.SameNotes(left, right), Is.False);
        Assert.That(ShieldRules.Loss(10f, 2f, -5f), Is.EqualTo(8f));
        Assert.That(ShieldRules.Loss(10f, -5f, 2f), Is.EqualTo(8f));
        Assert.That(ShieldRules.Loss(3f, 2f, 5f), Is.Zero);
    }

    [Test]
    public void MassTurns_CountAnew_InEveryFrame()
    {
        var turns = new MassTurns<string, int>();
        for (int i = 0; i < MassTurns<string, int>.AlwaysNow; i++)
        {
            Assert.That(turns.MayNow(0, $"{i}"), Is.True);
        }

        Assert.That(turns.Spent(0, 1d), Is.EqualTo(1d));
        Assert.That(turns.Spent(0, MassTurns<string, int>.FrameMs - 1d), Is.EqualTo(MassTurns<string, int>.FrameMs));
        Assert.That(turns.MayNow(0, "one more"), Is.False);
        Assert.That(turns.MayNow(1, "one more"), Is.True);
        Assert.That(turns.Spent(2, 2d), Is.EqualTo(2d));
    }

    [Test]
    public void MassTurns_AThingThatWaits_TakesNoTurnOfAnother()
    {
        var turns = new MassTurns<string, int>();
        turns.Wait("rock", 1);
        for (int i = 0; i < MassTurns<string, int>.AlwaysNow; i++)
        {
            Assert.That(turns.MayNow(0, "rock"), Is.False);
        }

        turns.Spent(0, MassTurns<string, int>.FrameMs);
        Assert.That(turns.MayNow(0, "tree"), Is.True);
        turns.Clear();
        Assert.That(turns.IsMass, Is.False);
        Assert.That(turns.MayNow(0, "rock"), Is.True);
    }

    [Test]
    public void Movement_AtItsLimits()
    {
        var turns = new AskTurns();
        turns.MayAsk(5, 1);
        Assert.That(turns.MayAsk(5, 15), Is.True);
        var sail = new SailMemory();
        Assert.That(sail.MustSet(1f, 0d), Is.True);
        Assert.That(sail.MustSet(1f, 0d), Is.False);
        Assert.That(sail.MustSet(1f, SailMemory.AnywaySeconds), Is.True);
        var rest = new RestState();
        rest.Note(1u, 1u, (0f, 0f, 1f), (0f, 0f, 0f, 1f), 0, true);
        rest.Note(2u, 1u, (0f, 0f, 1f), (0f, 0f, 0f, 1f), 1, true);
        Assert.That(rest.MayBeStill(2u, 1u), Is.False);
        rest.Note(2u, 1u, (0f, 0f, 1f), (0f, 0f, 0f, 1f), 2, true);
        Assert.That(rest.MayBeStill(2u, 1u), Is.True);
    }

    [Test]
    public void Visits_AtTheirLimits()
    {
        Assert.That(VisitRules.Rests(VisitRules.Idle, true, false), Is.False);
        Assert.That(VisitRules.Rests(VisitRules.Far, false, true), Is.False);
        Assert.That(VisitRules.Rests(0d, true, false), Is.True);
        Assert.That(VisitRules.MayWait(0d, 0d, 1d), Is.True);
        Assert.That(VisitRules.MayWait(10d, 5d, 15d), Is.True);
        Assert.That(VisitRules.MayWait(VisitRules.Slow, 0d, 100d), Is.False);
        Assert.That(VisitRules.MayWait(-1d, 0d, 100d), Is.False);
        Assert.That(VisitRules.MayWait(VisitRules.Slow + 10d, 0d, 100d), Is.False);
        Assert.That(VisitRules.MayWait(10d, 50d, 15d), Is.False);
    }
}
