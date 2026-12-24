// BelongingsTests.cs - unit tests: bushes change hands rarely (OWN-08), a step into a zone counts once (OWN-02), and
// nobody waits for ever to leave (NET-16).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class BelongingsTests
{
    [TestCase(3f, 60f, true)]
    [TestCase(3f, 20f, false)]
    [TestCase(20f, 60f, false)]
    [TestCase(3f, float.PositiveInfinity, true)]
    public void ChangesHands_OnlyFromSomebodyWhoIsAway(float mine, float owners, bool changes)
    {
        Assert.That(PickRules.ChangesHands(mine, owners), Is.EqualTo(changes));
    }

    [Test]
    public void ChangesHands_NeverToAndFro()
    {
        for (float a = 0f; a < 40f; a += 1f)
        {
            for (float b = 0f; b < 40f; b += 1f)
            {
                Assert.That(PickRules.ChangesHands(a, b) && PickRules.ChangesHands(b, a), Is.False);
            }
        }
    }

    [Test]
    public void Stepped_OnceForEveryZone()
    {
        var steps = new ZoneSteps<long>();
        Assert.That(steps.Stepped(1L, 0, 0), Is.False);
        Assert.That(steps.Stepped(1L, 0, 1), Is.True);
        Assert.That(steps.Stepped(1L, 0, 1), Is.False);
        Assert.That(steps.Stepped(2L, 0, 1), Is.False, "another player");
    }

    [Test]
    public void Add_IsServedAtOnceWhenNobodyWaits()
    {
        var round = new OneByOne<int>();
        round.Add(5);
        Assert.That(round.Share(1d / 60d), Is.EqualTo(1));
        Assert.That(round.Take(), Is.EqualTo(5));
    }

    [Test]
    public void GoesOn_UntilEverythingArrived()
    {
        var wait = new LeaveWait();
        Assert.That(wait.GoesOn(9000, 0d), Is.True);
        Assert.That(wait.GoesOn(500, 0.2d), Is.True);
        Assert.That(wait.GoesOn(0, 0.3d), Is.False);
    }

    [Test]
    public void GoesOn_ADeadLineIsGivenUp()
    {
        var wait = new LeaveWait();
        wait.GoesOn(9000, 0d);
        Assert.That(wait.GoesOn(9000, 1d), Is.True);
        Assert.That(wait.GoesOn(9000, 1.6d), Is.False);
    }

    [Test]
    public void GoesOn_NeverLongerThanFiveSeconds()
    {
        var wait = new LeaveWait();
        int bytes = 1000000;
        double waited = 0d;
        while (wait.GoesOn(bytes, waited))
        {
            waited += 0.1d;
            bytes -= 10;
        }

        Assert.That(waited, Is.EqualTo(LeaveWait.Longest).Within(0.11d));
    }
}
