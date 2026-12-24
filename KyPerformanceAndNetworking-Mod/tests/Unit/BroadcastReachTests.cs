// BroadcastReachTests.cs - unit tests: a message is only left out for a player who cannot have the object (NET-14).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class BroadcastReachTests
{
    [TestCase(0, 0, 4, true)]
    [TestCase(9, -9, 4, true)]
    [TestCase(10, 0, 4, false)]
    [TestCase(0, -10, 4, false)]
    [TestCase(12, 3, 10, true)]
    [TestCase(13, 3, 10, false)]
    public void Matters_ToTheLongestViewAndTwoZonesMore(int x, int y, int ownView, bool expected)
    {
        Assert.That(BroadcastReach.Matters(x, y, ownView), Is.EqualTo(expected));
    }
}
