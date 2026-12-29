// DiceTests.cs - unit tests: dice for tests that can be repeated (T-301).

using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: dice for tests that can be repeated (T-301).</summary>
[TestFixture]
internal sealed class DiceTests
{
    [Test]
    public void TheSameStart_ThrowsTheSameRow()
    {
        double[] first = Row(7);
        double[] again = Row(7);
        double[] other = Row(8);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(again, Is.EqualTo(first));
            Assert.That(other, Is.Not.EqualTo(first));
        }
    }

    [Test]
    public void AllNumbers_ComeEquallyOften()
    {
        double[] all = Row(1, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(all, Is.All.InRange(0d, 0.9999999999999999d));
            Assert.That(Enumerable.Range(0, 10).Select(tenth => all.Count(one => (int)(one * 10d) == tenth)),
                Is.All.InRange(1800, 2200));
        }
    }

    private static double[] Row(int start, int count = 20)
    {
        var dice = new Dice(start);
        return Enumerable.Range(0, count).Select(_ => dice.Throw()).ToArray();
    }
}
