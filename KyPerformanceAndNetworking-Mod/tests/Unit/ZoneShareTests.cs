// ZoneShareTests.cs - unit tests: the ownership pass of a city is spread, and ends in time (OWN-17).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ZoneShareTests
{
    [TestCase(0, 0.01d, ZoneShare.Fewest)]
    [TestCase(100000, 0.01d, ZoneShare.Fewest)]
    [TestCase(1000000, 0.01d, 10000, Description = "ten players in a city of 100,000")]
    [TestCase(100000, 0.05d, 5000, Description = "a slow server")]
    public void PerFrame_EverythingInASecond(int waiting, double frame, int expected)
    {
        Assert.That(ZoneShare.PerFrame(waiting, frame), Is.EqualTo(expected));
    }
}
