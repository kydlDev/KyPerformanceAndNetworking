// ServerCreatureTests.cs - unit tests: what a server that runs creatures needs, takes and gives back (OWN-13 to 16).

using System.Linq;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: what a server that runs creatures needs, takes and gives back (OWN-13 to 16).</summary>
[TestFixture]
internal sealed class ServerCreatureTests
{
    private const double Fast = 1d / 30d;
    private const double Slow = 1d / 10d;

    [Test]
    public void Cells_AreNeeded_AroundACreature_AndNowhereElse()
    {
        var cells = new NeededCells(3);
        cells.Add(-1f, 1f);
        Assert.That(cells.Count, Is.EqualTo(49));
        Assert.That(cells.Has(-1f, 1f), Is.True);
        Assert.That(cells.Has(-64f, 63.9f), Is.True);
        Assert.That(cells.Has(-64.1f, 1f), Is.False);
        Assert.That(cells.Has(48f, 1f), Is.False);
        cells.Add(-2f, 2f);
        Assert.That(cells.Count, Is.EqualTo(49), "two creatures in one square count once");
        cells.Clear();
        Assert.That(cells.Has(-1f, 1f), Is.False);
    }

    [Test]
    public void Health_ShortPauseChangesNothing_TenSlowSecondsDo()
    {
        var health = new ServerHealth();
        Pass(health, Slow, 5d);
        Pass(health, Fast, 20d);
        Assert.That(health.Runs, Is.True);
        Pass(health, Slow, 15d);
        Assert.That(health.Runs, Is.False);
    }

    [Test]
    public void Health_ComesBackOnlyAfterALongGoodTime()
    {
        var health = new ServerHealth();
        Pass(health, Slow, 15d);
        Pass(health, Fast, 40d);
        Assert.That(health.Runs, Is.False);
        Pass(health, Fast, 15d);
        Assert.That(health.Runs, Is.True);
    }

    [Test]
    public void Health_OneFrameTellsOfTheChange()
    {
        var health = new ServerHealth();
        int changes = Enumerable.Range(0, 300).Count(_ => health.See(Slow));
        Assert.That(changes, Is.EqualTo(1));
    }

    [Test]
    public void Health_ErrorsInCreatures_EndItForGood_ButNotOneNowAndThen()
    {
        var health = new ServerHealth();
        for (int i = 1; i <= 20; i++)
        {
            health.Error(i * 61d);
        }

        Assert.That(health.Broken, Is.False);
        for (int i = 0; i < ServerHealth.MostErrors; i++)
        {
            health.Error(5000d + i);
        }

        Assert.That(health.Broken, Is.True);
        Pass(health, Fast, 100d);
        Assert.That(health.Runs, Is.False);
    }

    [TestCase(true, true, 31d, true)]
    [TestCase(false, true, 31d, false)]
    [TestCase(true, false, 31d, false)]
    [TestCase(true, true, 30d, false)]
    public void Takes_OnlyACalmOne_ThatIsReady_AndNotJustGivenAway(bool calm, bool ready, double since, bool expected)
    {
        Assert.That(ServerRules.Takes(calm, ready, since), Is.EqualTo(expected));
    }

    [Test]
    public void Busiest_TakesTheMostCreatures_FarFromPlayersAndFromEachOther()
    {
        (float, float, int)[] places = { (0f, 0f, 9), (1000f, 0f, 3), (1100f, 0f, 8), (3000f, 0f, 5), (5000f, 0f, 0) };
        (float, float)[] players = { (50f, 0f) };
        Assert.That(ServerRules.Busiest(places, players, 5, 400f), Is.EqualTo(new[] { (1100f, 0f), (3000f, 0f) }));
        Assert.That(ServerRules.Busiest(places, players, 1, 400f), Is.EqualTo(new[] { (1100f, 0f) }));
        Assert.That(ServerRules.Busiest(places, players, 0, 400f), Is.Empty);
    }

    private static void Pass(ServerHealth health, double frame, double seconds)
    {
        for (double at = 0d; at < seconds; at += frame)
        {
            health.See(frame);
        }
    }
}
