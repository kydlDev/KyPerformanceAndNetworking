// HazeRulesTests.cs - unit tests: fewer clouds of storm haze hide as much as all of them did (REN-34).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HazeRulesTests
{
    [TestCase(32f, 1200, true, Description = "the haze of a snowstorm")]
    [TestCase(0.2f, 2000, false, Description = "snowflakes")]
    [TestCase(20f, 125, true, Description = "a small layer of the same storm, or the slider leaves too much")]
    [TestCase(20f, 0, false, Description = "a layer without clouds")]
    public void LargeClouds_AreHaze(float size, int most, bool haze)
    {
        Assert.That(HazeRules.IsHaze(size, most), Is.EqualTo(haze));
    }

    [TestCase(1200, 100, 1200)]
    [TestCase(1200, 50, 600)]
    [TestCase(1200, 20, 240)]
    public void Count_IsTheShare(int usual, int percent, int count)
    {
        Assert.That(HazeRules.Count(usual, percent), Is.EqualTo(count));
    }

    [TestCase(0.1f, 50)]
    [TestCase(0.588f, 50)]
    [TestCase(0.3f, 35)]
    public void FewerClouds_HideAsMuchTogether(float usual, int percent)
    {
        double all = Math.Pow(1d - usual, 100d / percent);
        Assert.That(1d - HazeRules.Density(usual, percent), Is.EqualTo(all).Within(0.001d));
    }

    [Test]
    public void Density_IsTheGamesOwn_WithAllClouds_AndNeverSolid()
    {
        Assert.That(HazeRules.Density(0.588f, 100), Is.EqualTo(0.588f));
        Assert.That(HazeRules.Density(0.9f, 20), Is.EqualTo(0.95f));
        Assert.That(HazeRules.Density(1f, 20), Is.EqualTo(1f));
    }
}
