// JoinGraceTests.cs - unit tests: only a player who is still loading gets more time (NET-17).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class JoinGraceTests
{
    private const float HeldAt = JoinGrace<string>.HeldAt;

    [Test]
    public void Silence_InTheWorld_IsWhatWasMeasured()
    {
        Assert.That(new JoinGrace<string>().Silence("a", true, 29f, 100f), Is.EqualTo(29f));
    }

    [Test]
    public void Silence_WhileLoading_IsHeldUntilTheLongestTime()
    {
        var grace = new JoinGrace<string>();
        Assert.That(grace.Silence("a", false, 22f, 22f), Is.EqualTo(22f));
        Assert.That(grace.Silence("a", false, 29f, 29f), Is.EqualTo(HeldAt));
        Assert.That(grace.Silence("a", false, 26f, 300f), Is.EqualTo(HeldAt));
        Assert.That(grace.Silence("a", false, 26f, 301f), Is.EqualTo(26f));
    }

    [Test]
    public void Silence_AfterHeWasInTheWorld_HisTimeStartsAgain()
    {
        var grace = new JoinGrace<string>();
        grace.Silence("a", false, 26f, 26f);
        grace.Silence("a", true, 1f, 200f);
        Assert.That(grace.Silence("a", false, 26f, 400f), Is.EqualTo(HeldAt));
        grace.Clear();
        Assert.That(grace.Silence("a", false, 26f, 900f), Is.EqualTo(HeldAt));
    }
}
