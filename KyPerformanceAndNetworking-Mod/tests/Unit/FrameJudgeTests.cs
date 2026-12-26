// FrameJudgeTests.cs - unit tests: what sets the frame rate (FND-09), and which work repeats most (FND-13).

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FrameJudgeTests
{
    [TestCase(16d, 15d, 6d, 9d, 1)]
    [TestCase(16d, 6d, 15d, 9d, 2)]
    [TestCase(16d, 6d, 9d, 15.5d, 3)]
    [TestCase(16d, 6d, 5d, 9d, 4)]
    [TestCase(16d, 0d, 0d, 0d, 0)]
    public void Vote_IsTheLongestPart(double frame, double main, double render, double card, int expected)
    {
        Assert.That(FrameJudge.Vote(frame, main, render, card), Is.EqualTo((FrameLimit)expected));
    }

    [TestCase(-1d, 0)]
    [TestCase(0.97d, 1)]
    [TestCase(0.5d, 6)]
    public void FromShare_ABusyMainThreadSetsTheRate(double share, int expected)
    {
        Assert.That(FrameJudge.FromShare(share), Is.EqualTo((FrameLimit)expected));
    }

    [Test]
    public void Answer_ChangesAfterThreeEqualSeconds()
    {
        var judge = new FrameJudge();
        Run(judge, 0d, 2d, FrameLimit.GraphicsCard);
        Assert.That(judge.Answer, Is.EqualTo(FrameLimit.Unknown));
        Run(judge, 2d, 5d, FrameLimit.GraphicsCard);
        Assert.That(judge.Answer, Is.EqualTo(FrameLimit.GraphicsCard));
        Run(judge, 5d, 6.5d, FrameLimit.MainThread);
        Assert.That(judge.Answer, Is.EqualTo(FrameLimit.GraphicsCard), "a short change does not count");
        Run(judge, 6.5d, 10d, FrameLimit.MainThread);
        Assert.That(judge.Answer, Is.EqualTo(FrameLimit.MainThread));
    }

    [Test]
    public void ALongFrameWithACollection_IsTheCollection()
    {
        var judge = new FrameJudge();
        for (int second = 0; second < 5; second++)
        {
            judge.Add(second, FrameLimit.MainThread, true, 4d);
        }

        Assert.That(judge.Answer, Is.EqualTo(FrameLimit.GarbageCollection));
    }

    [Test]
    public void WorstRepeats_TheMostSkippedFirst()
    {
        WorkCounter few = Counter(1, 2);
        WorkCounter many = Counter(3, 9);
        string text = WorkCounter.WorstRepeats(new[] { ("A", few), ("B", many), ("C", Counter(5, 0)) });
        Assert.That(text, Is.EqualTo("B 9 of 12, A 2 of 3"));
    }

    private static WorkCounter Counter(int done, int skipped)
    {
        var counter = new WorkCounter();
        for (int i = 0; i < done + skipped; i++)
        {
            counter.Count(i < done);
        }

        return counter;
    }

    private static void Run(FrameJudge judge, double from, double to, FrameLimit vote)
    {
        for (double now = from; now < to; now += 1d / 60d)
        {
            judge.Add(now, vote, false, 1d);
        }
    }
}
