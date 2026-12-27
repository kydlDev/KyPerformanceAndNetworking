// BroadcastReachTests.cs - unit tests: a message is only left out for a player who cannot have the object (NET-14).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class BroadcastReachTests
{
    [TestCase(0, 0, 2, true)]
    [TestCase(4, -4, 2, true, Description = "the usual view and two zones more")]
    [TestCase(5, 0, 2, false)]
    [TestCase(0, -5, 2, false)]
    [TestCase(7, 0, 7, true, Description = "the longest view of the game")]
    [TestCase(8, 0, 7, false, Description = "more than 512 m")]
    [TestCase(7, 0, 6, true)]
    [TestCase(8, 0, 6, false, Description = "more than 512 m")]
    [TestCase(10, 3, 10, true, Description = "a mod lets him see farther")]
    [TestCase(11, 3, 10, false)]
    public void Matters_ToHisViewAndTwoZonesMore_ButNeverBeyond512Metres(int x, int y, int view, bool expected)
    {
        Assert.That(BroadcastReach.Matters(x, y, view), Is.EqualTo(expected));
    }
}
