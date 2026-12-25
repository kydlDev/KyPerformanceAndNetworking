// SmokeShareTests.cs - unit tests: the wished share of the smoke is drawn, evenly spread (REN-26).

using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SmokeShareTests
{
    [TestCase(0)]
    [TestCase(20)]
    [TestCase(33)]
    [TestCase(100)]
    public void IsDrawn_AsManyOfAHundredAsWished(int percent)
    {
        Assert.That(Enumerable.Range(0, 1000).Count(i => SmokeShare.IsDrawn(i, percent)), Is.EqualTo(percent * 10));
    }

    [Test]
    public void IsDrawn_EveryFifthAtTwentyPercent()
    {
        var drawn = Enumerable.Range(0, 20).Where(i => SmokeShare.IsDrawn(i, 20)).ToList();
        Assert.That(drawn, Is.EqualTo(new[] { 4, 9, 14, 19 }));
    }
}
