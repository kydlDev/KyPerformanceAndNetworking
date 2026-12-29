// ConsentRulesTests.cs - whose checkbox counts for a change of the gameplay (D-020).

using System.Linq;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ConsentRulesTests
{
    [Test]
    public void OwnWorld_OnlyTheOwnCheckboxCounts([Values] bool serverDecides, [Values] bool own, [Values] bool server)
    {
        Assert.That(ConsentRules.Allows(serverDecides, true, own, server), Is.EqualTo(own));
    }

    [Test]
    public void OnAServer_ItsCheckboxCountsForWhatItDecides([Values] bool own, [Values] bool server)
    {
        Assert.That(ConsentRules.Allows(true, false, own, server), Is.EqualTo(server));
    }

    [Test]
    public void OnAServer_ThePlayersOwnCountsForHisOwnPc([Values] bool own, [Values] bool server)
    {
        Assert.That(ConsentRules.Allows(false, false, own, server), Is.EqualTo(own));
    }

    [TestCase(true, false, ExpectedResult = true)]
    [TestCase(false, true, ExpectedResult = true)]
    [TestCase(false, false, ExpectedResult = false)]
    public bool OnlyTheServerAndAnAdmin_AnswerForTheServer(bool ownWorld, bool admin)
    {
        return ConsentRules.CountsForServer(ownWorld, admin);
    }

    [Test]
    public void TheServerIsTold_OnlyWhenAnAdminWhoSaidYesSwitchesAChangeOn([Values] bool switchedOn,
        [Values] bool ownWorld, [Values] bool admin, [Values] bool own, [Values] bool server)
    {
        bool expected = new[] { switchedOn, !ownWorld, admin, own, !server }.All(one => one);

        Assert.That(ConsentRules.TellsServer(switchedOn, ownWorld, admin, own, server), Is.EqualTo(expected));
    }
}
