// RainShareTests.cs - unit tests: less rain in a house, all of it outside, and no step at the door (REN-27).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RainShareTests
{
    [TestCase(1f, true, 20, 10f, 0.2f, Description = "in a house")]
    [TestCase(1f, true, 0, 10f, 0f, Description = "none in a house")]
    [TestCase(1f, true, 100, 10f, 1f, Description = "all in a house: the game's rain")]
    [TestCase(0.2f, false, 20, 10f, 1f, Description = "outside again")]
    [TestCase(1f, true, 20, 0.2f, 0.9f, Description = "slowly down")]
    [TestCase(0.2f, false, 20, 0.2f, 0.3f, Description = "slowly up")]
    public void Next_TowardsWhatThePlaceAsksFor(float now, bool sheltered, int percent, float seconds, float expected)
    {
        Assert.That(RainShare.Next(now, sheltered, percent, seconds), Is.EqualTo(expected).Within(1e-5));
    }
}
