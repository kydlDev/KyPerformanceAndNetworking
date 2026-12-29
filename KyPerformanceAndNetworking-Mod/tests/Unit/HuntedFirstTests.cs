// HuntedFirstTests.cs - unit tests: the hunted player runs the creature when he can (OWN-01, OWN-13).

using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HuntedFirstTests
{
    private const long Archer = 1L;
    private const long Victim = 2L;

    private static PlayerPc Player(long id, double delay = 40d, double penalty = 0d, bool silent = false,
        double distance = 10d, bool canRun = true)
    {
        return new PlayerPc(id, delay, penalty, silent, 0, distance, canRun);
    }

    [Test]
    public void TheHuntedPlayer_RunsIt_AlsoWhenSomebodyElseIsNearerAndFaster()
    {
        PlayerPc[] players = { Player(Archer, 5d, distance: 3d), Player(Victim, 200d, distance: 40d) };
        Assert.That(HuntedFirst.Pick(Victim, players), Is.EqualTo(Victim));
    }

    [Test]
    public void ItHuntsNobody_OrSomebodyUnknown_TheCostsDecide()
    {
        PlayerPc[] players = { Player(Archer), Player(Victim) };
        Assert.That(HuntedFirst.Pick(HuntedFirst.Nobody, players), Is.EqualTo(HuntedFirst.Nobody));
        Assert.That(HuntedFirst.Pick(77L, players), Is.EqualTo(HuntedFirst.Nobody));
    }

    [TestCase(251d, 0d, false, 10d, true, TestName = "TheHuntedOne_WithABadLine_DoesNotRunIt")]
    [TestCase(40d, 150d, false, 10d, true, TestName = "TheHuntedOne_WithAStrugglingPc_DoesNotRunIt")]
    [TestCase(40d, 0d, true, 10d, true, TestName = "TheHuntedOne_WhoIsSilent_DoesNotRunIt")]
    [TestCase(40d, 0d, false, 100d, true, TestName = "TheHuntedOne_WhoIsFarAway_DoesNotRunIt")]
    [TestCase(40d, 0d, false, 10d, false, TestName = "TheHuntedOne_WhoDoesNotHaveItYet_DoesNotRunIt")]
    public void Pick_Refuses(double delay, double penalty, bool silent, double distance, bool canRun)
    {
        PlayerPc[] players = { Player(Archer), Player(Victim, delay, penalty, silent, distance, canRun) };
        Assert.That(HuntedFirst.Pick(Victim, players), Is.EqualTo(HuntedFirst.Nobody));
    }

    [Test]
    public void OnlyBadOnes_CountsPlayersWhoAreNear()
    {
        PlayerPc bad = Player(Archer, 400d);
        Assert.That(HuntedFirst.HasOnlyBadOnes(new[] { bad, Player(Victim, distance: 200d) }), Is.True);
        Assert.That(HuntedFirst.HasOnlyBadOnes(new[] { bad, Player(Victim) }), Is.False);
        Assert.That(HuntedFirst.HasOnlyBadOnes(new[] { Player(Victim, distance: 200d) }), Is.False, "nobody is near");
    }

    [Test]
    public void TwoPlayersInTurn_DoNotPullItBackAndForth()
    {
        var calm = new CalmMoves<int>();
        calm.Moved(1, Archer, 0d);
        bool back = false;
        for (int look = 0; look < 100; look++)
        {
            back = back || calm.Moves(1, Archer, CalmMoves<int>.Margin, 30d + 2d * look);
        }

        Assert.That(back, Is.False);
    }
}
