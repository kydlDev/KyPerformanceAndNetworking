// PlantTimesTests.cs - unit tests: a plant waits for its time and is never forgotten (FIX-08, SIM-16).

using KyPerformanceAndNetworking.Features.Fixes.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PlantTimesTests
{
    [TestCase(100f, 110f, false)]
    [TestCase(109.9f, 110f, false)]
    [TestCase(110f, 110f, true)]
    [TestCase(500f, 110f, true)]
    public void IsDue_WhenItsTimeHasCome(float now, float next, bool expected)
    {
        Assert.That(PlantTimes.IsDue(now, next), Is.EqualTo(expected));
    }
}
