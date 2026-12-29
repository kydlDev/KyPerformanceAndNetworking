// DrawingEdgeTests.cs - unit tests: what is drawn, exactly at the limits of its rules.

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class DrawingEdgeTests
{
    [Test]
    public void CellRules_AtTheirLimits()
    {
        Assert.That(CellRules.DetailFor(CellRules.Far), Is.EqualTo(BlockDetail.Middle));
        Assert.That(CellRules.DetailFor(CellRules.Coarse), Is.EqualTo(BlockDetail.Coarse));
        Assert.That(CellRules.NeedsFiner(BlockDetail.Middle, CellRules.Far), Is.False);
        Assert.That(CellRules.NeedsFiner(BlockDetail.Coarse, CellRules.DetailDistance(BlockDetail.Coarse)), Is.False);
        Assert.That(CellRules.NeedsFiner(BlockDetail.Fine, 10f), Is.False);
        Assert.That(CellRules.DetailDistance(BlockDetail.Fine), Is.EqualTo(1f));
        Assert.That(CellRules.IsOne(BlockDetail.Middle, false, CellRules.Far), Is.False);
        Assert.That(CellRules.GivesWay(4f + CellRules.Side, 4f), Is.False);
        Assert.That(CellRules.MayBuild(CellRules.LeastPieces, CellRules.QuietSeconds, 0f), Is.True);
        Assert.That(CellRules.Distance((0, 0, 0), 8f, 8f, 20f), Is.EqualTo(4f));
        Assert.That(CellRules.Distance((2, 0, 0), 0f, 8f, 8f), Is.EqualTo(32f));
    }

    [Test]
    public void CellRules_BeginAt_MovesTheOtherLimits()
    {
        try
        {
            CellRules.BeginAt(60f, false);
            Assert.That(CellRules.Coarse, Is.EqualTo(110f));
            Assert.That(CellRules.MayBuild(CellRules.LeastPieces, CellRules.QuietSeconds, 60f), Is.False);
            Assert.That(CellRules.MayBuild(CellRules.LeastPieces, CellRules.QuietSeconds, 61f), Is.True);
        }
        finally
        {
            CellRules.BeginAt(CellRules.UsualFar, true);
        }

        Assert.That(CellRules.Coarse, Is.EqualTo(CellRules.UsualCoarse));
    }

    [Test]
    public void EarlyStart_LeavesTheFirstFramesOut_AndTakesTheMiddleOne()
    {
        var trial = new EarlyStartTrial();
        double now = 0d;
        for (int i = 1; i < EarlyStartTrial.Settling + EarlyStartTrial.Frames; i++)
        {
            Assert.That(trial.Frame(EarlyStartTrial.Settling + EarlyStartTrial.Frames - i, now++), Is.False, $"{i}");
        }

        Assert.That(trial.Frame(0d, now++), Is.True);
        for (int i = 0; i < EarlyStartTrial.Settling + EarlyStartTrial.Frames; i++)
        {
            trial.Frame(5d, now++);
        }

        // 39 down to 0 were measured, so the middle one of them is 20
        Assert.That(trial.UsualMs, Is.EqualTo(20d));
        Assert.That(trial.EarlyMs, Is.EqualTo(5d));
    }

    [Test]
    public void FogAndRainAndShares_AtTheirLimits()
    {
        Assert.That(FogReach.IsWorthIt(50f, 52f), Is.True);
        Assert.That(RainShare.Next(0.6f, true, 50, 0.5f), Is.EqualTo(0.5f));
        Assert.That(PictureShare.MayGo(false, 0.5f, 0.5f), Is.False);
        Assert.That(PictureShare.MayGo(false, 0.55f, 0.5f), Is.False);
        Assert.That(HazeRules.IsHaze(8f, 300), Is.True);
        Assert.That(RoofRules.Covers(true, false, (RoofRules.FloorSide, RoofRules.FloorThickness, RoofRules.FloorSide)),
            Is.True);
        Assert.That(SignReach.MayGo(false, SignReach.Goes), Is.False);
        Assert.That(SignReach.MayGo(true, SignReach.Comes), Is.False);
    }

    [Test]
    public void Reflection_IsDue_InEveryDirection()
    {
        var need = new ReflectionNeed();
        need.Taken(0d, (0f, 0f, 0f), "Clear");
        Assert.That(need.IsDue(1d, (0f, 2f, 0f), "Clear"), Is.True);
        Assert.That(need.IsDue(1d, (0f, 0f, 2f), "Clear"), Is.True);
        Assert.That(need.IsDue(1d, (1.2f, 0f, 0f), "Clear"), Is.False);
        Assert.That(need.IsDue(1d, (ReflectionNeed.Moved, 0f, 0f), "Clear"), Is.False);
        Assert.That(need.IsDue(0d, (0f, 0f, 0f), "Clear"), Is.False);
    }

    [Test]
    public void Hidden_AtItsLimits_AndWhereItLooks()
    {
        Assert.That(HiddenRules.HasMoved(0.1f), Is.False);
        Assert.That(HiddenRules.IsCalm(1.5f), Is.False);
        Assert.That(HiddenRules.KeepsShadow(10f), Is.False);
        Assert.That(HiddenRules.Next(HiddenRules.Looks, false), Is.EqualTo(HiddenRules.Looks));
        Assert.That(HiddenRules.Place(0, 1), Is.EqualTo((-0.85f, 0f, -0.85f)));
    }

    [Test]
    public void Mist_Ready_CountsUpAndBeginsAgain()
    {
        float timer = 0f;
        Assert.That(MistPace.Ready(ref timer, MistPace.Look * 1.5f), Is.False);
        Assert.That(timer, Is.EqualTo(MistPace.Look));
        Assert.That(MistPace.Ready(ref timer, MistPace.Look * 1.5f), Is.True);
        Assert.That(timer, Is.Zero);
        Assert.That(MistPace.Ready(ref timer, MistPace.Look), Is.False);
    }

    [Test]
    public void Water_HalfDeep_HalfTheWaves()
    {
        (float up, float down) = WaterBox.Waves(new[] { 1f, 5f });
        Assert.That(up, Is.EqualTo(12.32f).Within(0.001f));
        Assert.That(down, Is.EqualTo(5.33f).Within(0.001f));
        Assert.That(WaterBox.IsBuried(new[] { 2f }, 1f, 2f, 1f), Is.False);
    }

    [Test]
    public void Governor_KeepsAStepThatHelps_ByTheLastSecondsOnly()
    {
        var governor = new Governor(1);
        Slow(governor, 0d);
        Assert.That(governor.Taken, Is.EqualTo(new[] { 0 }));

        // the first half of the try is still slow, that does not count
        Try(governor, 20d, 20d, 20d, 20d, 10d, 10d, 10d, 10d);
        Assert.That(governor.Taken, Is.EqualTo(new[] { 0 }));

        // nothing is left to take, however slow it is
        for (int i = 0; i < Governor.BadSeconds * 2; i++)
        {
            Assert.That(governor.Second(20d, 20d, 10d, false), Is.False);
        }

        Assert.That(governor.Taken, Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void Governor_OneGoodSecond_DoesNotMakeAStepUseful()
    {
        var governor = new Governor(2);
        Slow(governor, 0d);
        Try(governor, 20d, 20d, 20d, 20d, 10d, 30d, 30d, 30d);
        Assert.That(governor.Taken, Is.Empty);
        Slow(governor, 20d);
        Assert.That(governor.Taken, Is.EqualTo(new[] { 1 }));

        // after Clear nothing is known any more
        governor.Clear();
        Assert.That(governor.Taken, Is.Empty);
        Slow(governor, 30d);
        Assert.That(governor.Taken, Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void Governor_AtItsLimits()
    {
        var governor = new Governor(1);
        for (int i = 0; i < Governor.BadSeconds * 2; i++)
        {
            Assert.That(governor.Second(0d, 100d * 1.08d, 100d, false), Is.False);
        }

        Slow(governor, 0d);
        Try(governor, 20d, 20d, 20d, 20d, 10d, 10d, 10d, 10d);
        for (int i = 1; i < Governor.GoodSeconds; i++)
        {
            Assert.That(governor.Second(10d, 5d, 10d, false), Is.False, $"{i}");
        }

        Assert.That(governor.Second(10d, 5d, 10d, false), Is.True);
        Assert.That(governor.Taken, Is.Empty);
    }

    private static void Slow(Governor governor, double now)
    {
        for (int i = 1; i < Governor.BadSeconds; i++)
        {
            Assert.That(governor.Second(now, 20d, 10d, false), Is.False);
        }

        Assert.That(governor.Second(now, 20d, 10d, false), Is.True);
    }

    /// The answer of the last second is true when the step did not help.
    private static void Try(Governor governor, params double[] frames)
    {
        foreach (double ms in frames.Take(Governor.TrySeconds - 1))
        {
            Assert.That(governor.Second(1d, ms, 10d, false), Is.False);
        }

        IEnumerable<double> last = frames.Skip(Governor.TrySeconds / 2);
        Assert.That(governor.Second(1d, frames[Governor.TrySeconds - 1], 10d, false),
            Is.EqualTo(last.Average() > 20d * 0.97d));
    }
}
