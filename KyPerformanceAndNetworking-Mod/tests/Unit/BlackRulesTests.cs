// BlackRulesTests.cs - unit tests: what is left out while the picture is black (STR-23).

using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class BlackRulesTests
{
    [Test]
    public void MustDraw_EveryFrameThatIsSeen_AndAFewBehindTheBlack()
    {
        Assert.That(Enumerable.Range(0, 80).All(frame => BlackRules.MustDraw(false, frame)), Is.True);
        Assert.That(Enumerable.Range(0, 80).Count(frame => BlackRules.MustDraw(true, frame)), Is.EqualTo(10));
    }

    [TestCase(1.02f, true, BlackRules.GameMoves + 0.01f)]
    [TestCase(1.02f, false, 1.02f, Description = "the picture is still seen")]
    [TestCase(3f, true, 3f, Description = "he is there already")]
    public void Clock_IsSetForwardOnlyBehindTheBlack(float clock, bool black, float expected)
    {
        Assert.That(BlackRules.Clock(clock, black), Is.EqualTo(expected));
    }
}
