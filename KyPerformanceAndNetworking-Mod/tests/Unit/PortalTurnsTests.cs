// PortalTurnsTests.cs - unit tests: when does a portal set its colour? (SIM-39)

using System.Linq;
using KyPerformanceAndNetworking.Features.Ambience.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PortalTurnsTests
{
    [TestCase(true, 0.99f, TestName = "WhileItLightsUp_InEveryFrame")]
    [TestCase(false, 0.01f, TestName = "WhileItGoesDark_InEveryFrame")]
    [TestCase(true, 0f, TestName = "TheOtherSideIsThereNow_AtOnce")]
    [TestCase(false, 1f, TestName = "TheOtherSideIsGone_AtOnce")]
    public void Fading(bool connected, float faded)
    {
        Assert.That(Enumerable.Range(1, 200).All(frame => PortalTurns.Must(7, connected, faded, frame)), Is.True);
    }

    [TestCase(true, 1f)]
    [TestCase(false, 0f)]
    public void Settled_OnlyNowAndThen_AndNotAllPortalsTogether(bool connected, float faded)
    {
        int[] turns = Enumerable.Range(0, 256).Where(frame => PortalTurns.Must(7, connected, faded, frame)).ToArray();
        Assert.That(turns, Is.EqualTo(new[] { 121, 249 }));
        Assert.That(PortalTurns.Must(8, connected, faded, 121), Is.False);
        Assert.That(PortalTurns.Must(-7, connected, faded, 7), Is.True, "numbers of made objects are negative");
    }
}
