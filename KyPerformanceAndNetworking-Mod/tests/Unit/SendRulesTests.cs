// SendRulesTests.cs - unit tests of the send pace, the speed of a line and the live position (NET-01 to NET-04).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SendRulesTests
{
    [TestCase(2, 0, false, 0.05d)]
    [TestCase(10, 0, false, 0.05d)]
    [TestCase(11, 0, false, 1d / 15d)]
    [TestCase(2, 1, false, 0.075d)]
    [TestCase(2, 50, false, 0.2d)]
    [TestCase(30, 50, false, 0.2d)]
    [TestCase(2, 0, true, 0.075d)]
    public void Interval_FollowsPlayersIdlenessAndFrames(int players, int idle, bool tight, double expected)
    {
        Assert.That(SendRules.Interval(players, 500, 1e9d, idle, tight), Is.EqualTo(expected).Within(1e-9));
    }

    [Test]
    public void Interval_KeepsTheUploadShare()
    {
        Assert.That(SendRules.Interval(10, 10000, 50000d, 0, false), Is.EqualTo(0.2d).Within(1e-9));
        Assert.That(SendRules.Interval(10, 10000, 0d, 0, false), Is.GreaterThan(1d));
    }

    [TestCase(1, 10000, 10000, 1e6d, true)]
    [TestCase(1, 3000, 3000, 1e6d, false, TestName = "MaySendMore_NothingMoreWaits")]
    [TestCase(8, 10000, 80000, 1e6d, false, TestName = "MaySendMore_EnoughPasses")]
    [TestCase(1, 10000, 10000, 40000d, false, TestName = "MaySendMore_HisShareIsUsedUp")]
    public void MaySendMore(int passes, int last, int turn, double share, bool expected)
    {
        Assert.That(SendRules.MaySendMore(passes, last, turn, share), Is.EqualTo(expected));
    }

    [TestCase(15360, 100, 0d, TestName = "QueueMs_AllOfItIsOnItsWay")]
    [TestCase(30720, 100, 100d, TestName = "QueueMs_HalfOfItWaits")]
    [TestCase(0, 0, 0d, TestName = "QueueMs_Nothing")]
    public void QueueMs(int waiting, int ping, double expected)
    {
        Assert.That(SendRules.QueueMs(waiting, ping), Is.EqualTo(expected).Within(1e-6));
    }

    [TestCase(true, 0f, true)]
    [TestCase(true, 200f, true)]
    [TestCase(true, 201f, false)]
    [TestCase(false, 0f, false)]
    public void UsesLivePosition_NotWhileTeleporting(bool known, float apart, bool expected)
    {
        Assert.That(SendRules.UsesLivePosition(known, apart), Is.EqualTo(expected));
    }
}
