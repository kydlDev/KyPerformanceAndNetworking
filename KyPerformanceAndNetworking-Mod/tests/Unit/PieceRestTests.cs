// PieceRestTests.cs - unit tests: only calm pieces sleep, and the look at the roof loses no time (SIM-27).

using KyPerformanceAndNetworking.Features.Buildings.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PieceRestTests
{
    [TestCase(100f, 100f, 60f, false, true, Description = "a finished wall")]
    [TestCase(100f, 80f, 60f, false, false, Description = "its support has just changed")]
    [TestCase(100f, 100f, 20f, false, false, Description = "a new piece, not checked yet")]
    [TestCase(100f, 100f, 60f, true, false, Description = "it stands in the rain, or nothing holds it")]
    public void MaySleep_OnlyWhenCalm(float before, float after, float age, bool wearing, bool expected)
    {
        Assert.That(PieceRest.MaySleep(before, after, age, wearing), Is.EqualTo(expected));
    }

    [TestCase(0.02f, 0f, 1d, 0.02f)]
    [TestCase(0.02f, 4f, 1d, 0.1f)]
    [TestCase(0.02f, 4f, 2d, 0.06f)]
    public void RoofSeconds_AsMuchAsWithoutTheSleep(float perCheck, float slept, double round, float expected)
    {
        Assert.That(PieceRest.RoofSeconds(perCheck, slept, round), Is.EqualTo(expected).Within(1e-6));
    }

    [TestCase(100, 5f)]
    [TestCase(5000, 5f)]
    [TestCase(60000, 60f)]
    [TestCase(1000000, 120f)]
    public void Longest_OnlyVeryLargeBasesSleepLonger(int pieces, float expected)
    {
        Assert.That(PieceRest.Longest(pieces, 0), Is.EqualTo(expected).Within(1e-4));
        Assert.That(PieceRest.Longest(pieces, 31), Is.InRange(expected * 0.6f, expected), "not all wake up together");
    }
}
