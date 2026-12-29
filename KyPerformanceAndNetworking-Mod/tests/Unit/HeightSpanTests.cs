// HeightSpanTests.cs - unit tests: how uneven is the ground, and when is it clear? (STR-39)

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HeightSpanTests
{
    [Test]
    public void Metres_BetweenTheLowestAndTheHighest()
    {
        var span = new HeightSpan();
        Assert.That(span.Metres, Is.Zero);
        bool[] tooMuch = new[] { 30f, 28f, 33f, 31f }.Select(height => span.Add(height, 5f)).ToArray();
        Assert.That(tooMuch, Is.All.False, "exactly the most is still allowed");
        Assert.That(span.Metres, Is.EqualTo(5f));
        Assert.That(span.Count, Is.EqualTo(4));
    }

    [Test]
    public void TooUneven_IsClear_WithTheHeightThatMakesItSo()
    {
        var span = new HeightSpan();
        Assert.That(span.Add(-5f, 2f), Is.False);
        Assert.That(span.Add(-3f, 2f), Is.False);
        Assert.That(span.Add(-2.9f, 2f), Is.True);
    }

    [Test]
    public void TheAnswer_IsAlwaysTheGamesOwn()
    {
        var dice = new Random(39);
        for (int round = 0; round < 20000; round++)
        {
            float[] heights = Enumerable.Range(0, 10).Select(_ => (float)(dice.NextDouble() * 20d - 10d)).ToArray();
            float most = (float)(dice.NextDouble() * 20d);
            float game = (float)((double)heights.Max() - heights.Min());
            var span = new HeightSpan();
            bool isOut = heights.Any(height => span.Add(height, most));
            Assert.That(isOut, Is.EqualTo(game > most));
            Assert.That(isOut || Exactly.Same(span.Metres, game), Is.True);
        }
    }
}
