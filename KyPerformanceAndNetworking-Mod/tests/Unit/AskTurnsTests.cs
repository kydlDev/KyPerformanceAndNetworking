// AskTurnsTests.cs - unit tests: the first question is asked at once, the next ones now and then (SIM-33).

using System.Linq;
using KyPerformanceAndNetworking.Features.Movement.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class AskTurnsTests
{
    [TestCase(5)]
    [TestCase(-812344)]
    [TestCase(int.MinValue)]
    public void First_AtOnce_ThenOncePerRound(int who)
    {
        var turns = new AskTurns();
        Assert.That(turns.MayAsk(who, 100), Is.True);
        Assert.That(Enumerable.Range(101, AskTurns.Frames).Count(frame => turns.MayAsk(who, frame)), Is.EqualTo(1));
    }

    [Test]
    public void Clear_AsksAtOnceAgain()
    {
        var turns = new AskTurns();
        turns.MayAsk(3, 0);
        Assert.That(turns.Waiting, Is.EqualTo(1));
        turns.Clear();
        Assert.That(turns.MayAsk(3, 1), Is.True);
    }
}
