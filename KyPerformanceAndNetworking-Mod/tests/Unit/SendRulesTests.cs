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

    [TestCase(-38912, 25000, true, TestName = "UsedItsRoom_ALargePacketWasNotFull_StillMoreMayWait")]
    [TestCase(-38912, 5000, false, TestName = "UsedItsRoom_ALargePacketWithLittle_NothingMoreWaits")]
    [TestCase(0, 10240, true, TestName = "UsedItsRoom_AFullPacketOfTheGame")]
    [TestCase(9000, 0, true, TestName = "UsedItsRoom_TheLineIsFull")]
    public void UsedItsRoom_OfALargePacket(int waiting, int records, bool expected)
    {
        Assert.That(SendRules.UsedItsRoom(waiting, records), Is.EqualTo(expected));
    }

    [TestCase(false, false, true, SendRules.FrameBudgetMs)]
    [TestCase(false, true, true, SendRules.ArrivalBudgetMs)]
    [TestCase(true, false, false, SendRules.ArrivalBudgetMs)]
    [TestCase(true, true, true, SendRules.RoomyBudgetMs)]
    public void Budget(bool arriving, bool much, bool roomy, double expected)
    {
        Assert.That(SendRules.Budget(arriving, much, roomy), Is.EqualTo(expected));
    }

    [TestCase(9000, true)]
    [TestCase(8000, false)]
    [TestCase(-14336, false, Description = "a larger packet is allowed")]
    public void HasNoRoom(int waiting, bool expected)
    {
        Assert.That(SendRules.HasNoRoom(waiting), Is.EqualTo(expected));
    }

    [TestCase(1, 10000, 10000, 1e6d, true)]
    [TestCase(1, 3000, 3000, 1e6d, false, TestName = "MaySendMore_NothingMoreWaits")]
    [TestCase(16, 10000, 160000, 1e6d, false, TestName = "MaySendMore_EnoughPasses")]
    [TestCase(1, 10000, 10000, 40000d, false, TestName = "MaySendMore_HisShareIsUsedUp")]
    public void MaySendMore(int passes, int last, int turn, double share, bool expected)
    {
        Assert.That(SendRules.MaySendMore(passes, last, turn, share), Is.EqualTo(expected));
    }

    [Test]
    public void Lead_TheGroundComesBeforeEveryWall_ButAChangeOfItDoesNot()
    {
        Assert.That(SendRules.Lead(true, false), Is.GreaterThan(500f));
        Assert.That(SendRules.Lead(true, true), Is.Zero);
        Assert.That(SendRules.Lead(false, false), Is.Zero);
    }

    [TestCase(0, 10300, true, Description = "ten kilobytes of records, packed to three")]
    [TestCase(4000, 6300, true, Description = "the second pass has less room, and used it up")]
    [TestCase(0, 6300, false, Description = "that was all there is")]
    [TestCase(9000, 0, true, Description = "the line itself is full")]
    public void UsedItsRoom_ByTheRecordsBeforePacking(int waiting, int records, bool expected)
    {
        Assert.That(SendRules.UsedItsRoom(waiting, records), Is.EqualTo(expected));
    }

    [TestCase(10240, 40, 5000d, false, 1e6d, SendRules.GameRate, TestName = "Rate_NeverBelowTheGamesOwn")]
    [TestCase(10240, 40, 200000d, false, 1e6d, 250000, TestName = "Rate_AlwaysTriesAQuarterMore")]
    [TestCase(200000, 140, 0d, false, 5e6d, 1250000, TestName = "Rate_IsEnoughForTheWindow")]
    [TestCase(200000, 140, 0d, false, 4e5d, 500000, TestName = "Rate_StaysNearTheShare")]
    [TestCase(200000, 140, 90000d, true, 5e6d, 90000, TestName = "Rate_ALineInTroubleIsNotPushed")]
    [TestCase(200000, 140, 100d, true, 5e6d, SendRules.CarefulRate, TestName = "Rate_ALineInTroubleStillGetsSome")]
    public void Rate(int window, int lowest, double sending, bool trouble, double share, int expected)
    {
        Assert.That(SendRules.Rate(window, lowest, sending, trouble, share), Is.EqualTo(expected));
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
