// FlickerPaceTests.cs - unit tests: near lamps flicker in every picture, far ones some times a second (REN-09).

using KyPerformanceAndNetworking.Features.Ambience.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FlickerPaceTests
{
    [TestCase(3f, 0f)]
    [TestCase(14.9f, 0f)]
    [TestCase(20f, 1f / 15f)]
    [TestCase(35f, 1f / 8f)]
    public void Pause_LongerFartherAway(float distance, float expected)
    {
        Assert.That(FlickerPace.Pause(distance), Is.EqualTo(expected));
    }
}
