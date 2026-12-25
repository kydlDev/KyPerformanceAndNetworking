// AnimationPaceTests.cs - unit tests of how often far figures are animated (CRW-01, CRW-02).

using System.Linq;
using KyPerformanceAndNetworking.Features.Figures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class AnimationPaceTests
{
    [TestCase(0, 100f, "Full", TestName = "the nearest of all, far away")]
    [TestCase(15, 60f, "Full", TestName = "one of the nearest sixteen")]
    [TestCase(50, 10f, "Full", TestName = "near, in a large crowd")]
    [TestCase(50, 30f, "Medium", TestName = "further away in a crowd")]
    [TestCase(50, 80f, "Low", TestName = "far away in a crowd")]
    public void Of_ByRankAndDistance(int rank, float distance, string expected)
    {
        Assert.That(AnimationPace.Of(Pace.Full, rank, distance).ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Of_AtABorder_DoesNotGoBackAndForth()
    {
        Pace pace = Pace.Full;
        int changes = 0;
        for (int i = 0; i < 100; i++)
        {
            Pace next = AnimationPace.Of(pace, 40, i % 2 == 0 ? 21f : 23f);
            changes += next == pace ? 0 : 1;
            pace = next;
        }

        for (int i = 0; i < 100; i++)
        {
            Pace next = AnimationPace.Of(pace, 40, i % 2 == 0 ? 54f : 56f);
            changes += next == pace ? 0 : 1;
            pace = next;
        }

        Assert.That(changes, Is.EqualTo(2));
    }

    [TestCase(5, 5)]
    [TestCase(60, 20)]
    [TestCase(144, 20)]
    public void Due_GivesTheWholeTime_InFewSteps(int framesPerSecond, int most)
    {
        float waited = 0f, given = 0f;
        int steps = 0;
        for (int frame = 0; frame < 10 * framesPerSecond; frame++)
        {
            waited += 1f / framesPerSecond;
            if (AnimationPace.Due(Pace.Medium, waited))
            {
                given += waited;
                waited = 0f;
                steps++;
            }
        }

        Assert.That(given, Is.EqualTo(10f).Within(0.11f), "nobody walks slower");
        Assert.That(steps, Is.LessThanOrEqualTo(10 * most));
    }

    [Test]
    public void Due_NeverForAFigureOfTheEngine_AndAHerdIsSpread()
    {
        Assert.That(AnimationPace.Due(Pace.Full, 10f), Is.False);
        Assert.That(Enumerable.Range(0, 5).Select(AnimationPace.Start).Distinct().Count(), Is.EqualTo(5));
        Assert.That(Enumerable.Range(0, 80).Select(AnimationPace.Start), Has.All.InRange(0f, 0.1f));
    }
}
