// RoomHazeTests.cs - unit tests: clear rooms in a storm, the game's haze outside, no step at the door (REN-29).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RoomHazeTests
{
    [TestCase(0.05f, 0f, 0.05f, Description = "a snowstorm outside")]
    [TestCase(0.05f, 1f, RoomHaze.Quiet, Description = "a snowstorm, seen from a room")]
    [TestCase(0.05f, 0.5f, 0.03f, Description = "going through the door")]
    [TestCase(0.003f, 1f, 0.003f, Description = "clear weather never gets hazier")]
    public void Density_OnlyLessThanTheWeather(float weather, float cleared, float expected)
    {
        Assert.That(RoomHaze.Density(weather, cleared), Is.EqualTo(expected).Within(1e-6));
    }

    [TestCase(0f, true, 10f, 1f)]
    [TestCase(1f, false, 10f, 0f)]
    [TestCase(0f, true, 0.2f, 0.1f, Description = "slowly in")]
    [TestCase(1f, false, 0.2f, 0.9f, Description = "slowly out")]
    public void Next_TowardsWhatThePlaceAsksFor(float now, bool inHouse, float seconds, float expected)
    {
        Assert.That(RoomHaze.Next(now, inHouse, seconds), Is.EqualTo(expected).Within(1e-6));
    }
}
