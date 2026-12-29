// LoadingEdgeTests.cs - unit tests: arriving, loading, memory, saving, settings and log lines, exactly at the limits of
// their rules.

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.LogLines.Domain;
using KyPerformanceAndNetworking.Features.Memory.Domain;
using KyPerformanceAndNetworking.Features.Saving.Domain;
using KyPerformanceAndNetworking.Features.SlowFrames.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LoadingEdgeTests
{
    [Test]
    public void FrameCap_AtItsLimits()
    {
        Assert.That(FrameCap.Ms(1, 1d, 0), Is.Zero);
        Assert.That(FrameCap.Holds(0d, 0d), Is.False);
        Assert.That(FrameCap.Holds(10d * 1.05d, 10d), Is.True);
    }

    [Test]
    public void FrameJudge_AtItsLimits()
    {
        Assert.That(FrameJudge.Vote(10d, 10d, 10d, 5d), Is.EqualTo(FrameLimit.MainThread));
        Assert.That(FrameJudge.Vote(10d, 5d, 10d, 10d), Is.EqualTo(FrameLimit.RenderThread));
        Assert.That(FrameJudge.Vote(100d, 85d, 0d, 0d), Is.EqualTo(FrameLimit.MainThread));
        Assert.That(FrameJudge.FromShare(0.85d), Is.EqualTo(FrameLimit.MainThread));
        Assert.That(FrameJudge.FromShare(0d), Is.EqualTo(FrameLimit.Picture));
    }

    [Test]
    public void FrameJudge_ThreeEqualRounds_TheMostVotesWin()
    {
        var judge = new FrameJudge();
        for (int round = 0; round < FrameJudge.EqualRounds; round++)
        {
            Assert.That(judge.Answer, Is.Not.EqualTo(FrameLimit.RenderThread));

            // the first look closes a round, the next ones are votes of the following one
            judge.Add(round, FrameLimit.RenderThread, true, 2d);
            judge.Add(round + 0.1d, FrameLimit.RenderThread, false, 5d);
            judge.Add(round + 0.2d, FrameLimit.RenderThread, true, 1d);
            judge.Add(round + 0.3d, FrameLimit.MainThread, false, 1d);
        }

        Assert.That(judge.Answer, Is.EqualTo(FrameLimit.RenderThread));
    }

    [Test]
    public void Arrival_AtItsLimits()
    {
        Assert.That(ArrivalRules.MustBeSent(false, ArrivalRules.Near), Is.True);
        Assert.That(ArrivalRules.NearIsThere(true, ArrivalRules.DenseRings + 1, ArrivalRules.Many), Is.True);
        Assert.That(ArrivalRules.MayEnd(ArrivalRules.Shortest, true, true, 0d), Is.False);
        Assert.That(ArrivalRules.MayEnd(ArrivalRules.ShortestUnasked, true, false, 9d), Is.False);
        Assert.That(ArrivalRules.MayEnd(9d, true, false, ArrivalRules.Quiet), Is.False);
    }

    [Test]
    public void CatchUpPace_WhenVeryMuchIsMissing_LongerFramesAreFine()
    {
        var pace = new CatchUpPace();
        pace.Look(12d, true, CatchUpPace.Huge + 1);
        Assert.That(pace.Ms, Is.EqualTo(CatchUpPace.StartMs + 0.25d));
        pace.Look(CatchUpPace.GoodMs, true, CatchUpPace.Huge + 1);
        Assert.That(pace.Ms, Is.EqualTo(CatchUpPace.StartMs + 0.5d));
        pace.Look(CatchUpPace.LateMs, true, CatchUpPace.Huge + 1);
        Assert.That(pace.Ms, Is.EqualTo(CatchUpPace.StartMs + 0.5d));
    }

    [Test]
    public void KeepListAndCalm_AtTheirLimits()
    {
        Assert.That(KeepList.IsDue(KeepList.Few, 0, 9f), Is.False);
        Assert.That(KeepList.IsDue(KeepList.Few + 1, 0, KeepList.Pause), Is.True);
        var calm = new SceneCalm();
        Assert.That(calm.MustLook((1, 1, 2), false, 0d), Is.True);
        calm.Looked(true);
        Assert.That(calm.MustLook((1, 1, 2), false, 0.1d), Is.False);
        calm.Clear();
        Assert.That(calm.MustLook((1, 1, 2), false, 0.1d), Is.True);
        Assert.That(calm.WasSafetyLook, Is.False);
    }

    [Test]
    public void WaitBook_TakesAWholeListAsItIs_AndForgetsIt()
    {
        var book = new WaitBook<int>();
        var order = new ViewOrder();
        var into = new List<int>();
        foreach (int number in new[] { 3, 1, 2 })
        {
            book.Put(0, (0, 0), number);
        }

        Assert.That(book.Take(0, order, Comparer<int>.Default.Compare, into), Is.Zero);
        Assert.That(book.TakenFrom, Is.EqualTo(int.MaxValue));
        Assert.That(book.Take(3, order, Comparer<int>.Default.Compare, into), Is.EqualTo(3));
        Assert.That(into, Is.EqualTo(new[] { 3, 1, 2 }));
        Assert.That(book.FirstRing(order), Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void Unload_AtItsLimits()
    {
        Assert.That(UnloadRules.Runs(UnloadRules.LongestSeconds, false, UnloadRules.MenuSeconds,
            UnloadRules.EmptySeconds, UnloadRules.LowMegabytes, false), Is.False);
        Assert.That(UnloadRules.Runs(0d, false, 0d, 0d, 0L, false), Is.True);
        Assert.That(UnloadRules.Runs(0d, false, 0d, 0d, -1L, false), Is.False);
    }

    [Test]
    public void Saving_AtItsLimits()
    {
        Assert.That(CalmMoment.Saves(CalmMoment.Longest, true, false, 0d), Is.False);
        Assert.That(CalmMoment.Saves(0d, false, false, CalmMoment.StillSeconds), Is.False);
        Assert.That(CloudBlock.Size(10, null), Is.EqualTo(10));
        Assert.That(CloudBlock.Size(10, new byte[4]), Is.EqualTo(4));
        Assert.That(FormatRules.PrintOf(new[] { "a", "b" }), Is.Not.EqualTo(FormatRules.PrintOf(new[] { "ab" })));
        Assert.That(FormatRules.PrintOf(new[] { "a" }), Does.Match("^[0-9a-f]{16}$"));
    }

    [Test]
    public void Settings_ReadsLinesThatLookOdd()
    {
        string[] lines =
        {
            "## Settings file v11.0", "Early = 1", "[A]", "Sum = a=b", "List = [1]", "Mark = a#", "[x = 1"
        };
        Assert.That(SettingsText.SaysAll(lines, "11.0", new[] { ("", "Early", "1") }), Is.True);
        Assert.That(SettingsText.SaysAll(lines, "1.0", new[] { ("", "Early", "1") }), Is.False);
        Assert.That(SettingsText.SaysAll(lines, "", new[] { ("A", "Sum", "a=b") }), Is.True);
        Assert.That(SettingsText.SaysAll(lines, "", new[] { ("A", "List", "[1]") }), Is.True);
        Assert.That(SettingsText.SaysAll(lines, "", new[] { ("A", "Mark", "a#") }), Is.True);
        Assert.That(SettingsText.SaysAll(lines, "", new[] { ("A", "[x", "1") }), Is.True);
        Assert.That(SettingsText.Choice(new[] { "On = true" }, "A", "On", false), Is.False);
        Assert.That(SettingsText.Choice(new[] { "[A]", "On = true" }, "A", "On", false), Is.True);
    }

    [Test]
    public void RepeatedLines_WithoutText_AndTheMostOftenFirst()
    {
        var lines = new RepeatedLines();
        Assert.That(lines.IsNew(new object(), "Mod", "Error", null), Is.True);
        Assert.That(lines.IsNew(new object(), "Mod", "Error", ""), Is.False);
        Assert.That(lines.IsNew(new object(), "Mod", "Error", "often"), Is.True);
        Assert.That(lines.IsNew(new object(), "Mod", "Error", "often"), Is.False);
        Assert.That(lines.IsNew(new object(), "Mod", "Error", "often"), Is.False);
        Assert.That(lines.TakeNews(), Is.EqualTo(new[] { (2, "[Error: Mod] often"), (1, "[Error: Mod] ") }));
        Assert.That(lines.TakeNews(), Is.Empty);
    }

    [TestCase(160, false)]
    [TestCase(161, true)]
    public void RepeatedLines_ShowsTheBeginningOfALongLine(int length, bool isCut)
    {
        var lines = new RepeatedLines();
        string text = new('x', length);
        lines.IsNew(new object(), "Mod", "Error", text);
        lines.IsNew(new object(), "Mod", "Error", text);
        string expected = $"[Error: Mod] {new string('x', 160)}{(isCut ? "..." : "")}";
        Assert.That(lines.TakeNews().Single().Line, Is.EqualTo(expected));
    }

    [Test]
    public void FrameCauses_NamesTheDearestFirst()
    {
        var causes = new FrameCauses();
        causes.Ran("Small", 16d);
        causes.Ran("Tiny", 15d);
        causes.Ran("Big", 40d);
        Assert.That(causes.FrameEnds(1d, FrameCauses.SlowMs, Array.Empty<string>()),
            Is.EqualTo("Slow frame, 80 ms: Big 40 ms, Small 16 ms"));
        causes.Ran("B", 30d);
        causes.Ran("A", 30d);
        Assert.That(causes.FrameEnds(9d, 90d, Array.Empty<string>()), Does.EndWith(": A 30 ms, B 30 ms"));
        causes.Ran("Old", 50d);
        causes.Clear();
        Assert.That(causes.FrameEnds(1d, 90d, Array.Empty<string>()), Does.Not.Contain("Old"));
    }

    [Test]
    public void FrameCauses_Summary_ByHand()
    {
        var causes = new FrameCauses();
        Assert.That(causes.Summary(100d), Is.Null);
        for (int i = 0; i < 2; i++)
        {
            causes.Ran("Big", 600d);
            causes.Ran("Small", 300d);
            causes.FrameEnds(110d + i, 1000d, Array.Empty<string>());
        }

        Assert.That(causes.Summary(100d + FrameCauses.SummarySeconds - 1d), Is.Null);
        Assert.That(causes.Summary(100d + FrameCauses.SummarySeconds), Is.EqualTo(
            $"Last 10 minutes: 2 slow frame(s), the longest 1000 ms. Mods that cost the most: Big {2d:0.0} ms per " +
            $"second, Small {1d:0.0} ms per second"));
    }
}
