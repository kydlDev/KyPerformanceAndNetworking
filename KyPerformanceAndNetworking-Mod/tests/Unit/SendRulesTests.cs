// SendRulesTests.cs - unit tests of the send pace, the send window and the live position (NET-01 to NET-03).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SendRulesTests
{
    [TestCase(2, 500, 0.05d)]
    [TestCase(10, 500, 0.05d)]
    [TestCase(11, 500, 1d / 15d)]
    [TestCase(2, 0, 0.1d)]
    public void Interval_FollowsPlayersAndIdleness(int players, int sent, double expected)
    {
        Assert.That(SendRules.Interval(players, sent, 1e9d), Is.EqualTo(expected).Within(1e-9));
    }

    [Test]
    public void Interval_KeepsTheUploadShare()
    {
        Assert.That(SendRules.Interval(10, 10000, 50000d), Is.EqualTo(0.2d).Within(1e-9));
        Assert.That(SendRules.Interval(10, 10000, 0d), Is.GreaterThan(1d));
    }

    [TestCase(5, 5, 10240)]
    [TestCase(150, 150, 32256)]
    [TestCase(400, 400, SendRules.LargestWindow)]
    public void Window_IsWhatTheLineCarriesInOneRoundTrip(int ping, int lowest, int expected)
    {
        Assert.That(SendRules.Window(ping, lowest, 1f), Is.EqualTo(expected));
    }

    [TestCase(300, 150, 1f, TestName = "Window_AQueueHasBuiltUp_UsesTheGamesLimit")]
    [TestCase(150, 150, 0.8f, TestName = "Window_DataIsLost_UsesTheGamesLimit")]
    public void Window_TroubledLine(int ping, int lowest, float quality)
    {
        Assert.That(SendRules.Window(ping, lowest, quality), Is.EqualTo(SendRules.GameWindow));
    }

    [Test]
    public void Window_AtTheLimitsOfTrouble_StaysOpen()
    {
        Assert.That(SendRules.Window(250, 150, 0.9f), Is.EqualTo(32256));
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
