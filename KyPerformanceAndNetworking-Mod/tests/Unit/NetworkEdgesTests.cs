// NetworkEdgesTests.cs - unit tests: the edges of the rules for travelling, for others and for the server.

using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Motion.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: the edges of the rules for travelling, for others and for the server.</summary>
[TestFixture]
internal sealed class NetworkEdgesTests
{
    [Test]
    public void TilesAhead_ToTheNorth_AreTheNorthernRow()
    {
        Assert.That(TilesAhead.Of(10, 20, 2, 0f, 10f),
            Is.EqualTo(new[] { (7, 23), (8, 23), (9, 23), (10, 23), (11, 23), (12, 23) }));
    }

    [Test]
    public void TilesAhead_NeverBesideOrBehind()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TilesAhead.Of(10, 20, 0, 10f, 0f), Is.EqualTo(new[] { (11, 19), (11, 20), (11, 21) }));
            Assert.That(TilesAhead.Of(10, 20, 0, 10f, 5f),
                Is.EqualTo(new[] { (11, 21), (11, 20), (10, 21), (11, 19) }));
        }
    }

    [Test]
    public void TilesAhead_OnlyForSomebodyFastEnough()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TilesAhead.Of(0, 0, 1, 5f, 0f), Is.Not.Empty);
            Assert.That(TilesAhead.Of(0, 0, 1, 4.9f, 0f), Is.Empty);
        }
    }

    [TestCase(2.9f, false)]
    [TestCase(3f, true)]
    [TestCase(200f, true)]
    [TestCase(200.1f, false)]
    public void PlacesInReach_TravellingBeginsAndEnds(float speed, bool travels)
    {
        Assert.That(PlacesInReach.Travels(speed), Is.EqualTo(travels));
    }

    [TestCase(320f, 0f, 10f, 0f, 32f)]
    [TestCase(100f, 80f, 10f, 0f, 10f)]
    [TestCase(100f, 100f, 10f, 10f, 10f)]
    [TestCase(180f, 0f, 3f, 0f, 60f)]
    public void PlacesInReach_ItsLimitsBelongToIt(float east, float north, float toEast, float toNorth, float seconds)
    {
        Assert.That(PlacesInReach.Seconds(east, north, toEast, toNorth), Is.EqualTo(seconds).Within(0.01f));
    }

    [Test]
    public void LateHit_ADodgeInTheMomentOfTheBlow_Counts()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(LateHit.WasDodged(0d, 0.2f), Is.True);
            Assert.That(LateHit.WasDodged(0.2f, 0.2f), Is.True);
            Assert.That(LateHit.WasDodged(0.21d, 0.2f), Is.False);
        }
    }

    [TestCase(0.3f, true)]
    [TestCase(-0.3f, true)]
    [TestCase(0.31f, false)]
    public void GroundOffset_AHandAboveTheGround_IsOnIt(float height, bool follows)
    {
        var offset = new GroundOffset();
        offset.Known(height, 0f);
        offset.Known(height, 0f);
        Assert.That(offset.Follows, Is.EqualTo(follows));
    }

    [Test]
    public void FarPause_IsOver_AtItsEnd_AndAfterClear()
    {
        var pause = new FarPause();
        Assert.That(pause.IsOpen(1L, 0d), Is.True);
        Assert.That(pause.IsOpen(1L, 0.2d), Is.False);
        Assert.That(pause.IsOpen(1L, FarPause.Seconds), Is.True);
        Assert.That(pause.IsOpen(1L, 0.6d), Is.False);
        pause.Clear();
        Assert.That(pause.IsOpen(1L, 0.6d), Is.True);
    }

    [Test]
    public void ServerHealth_TheAverage_FollowsWithinTwoSeconds()
    {
        var health = new ServerHealth();
        health.See(1d);
        Assert.That(health.Average, Is.EqualTo(0.52d).Within(0.0001d));
        health.See(3d);
        Assert.That(health.Average, Is.EqualTo(3d).Within(0.0001d));
    }

    [Test]
    public void ServerHealth_TenSlowSeconds_AreEnough()
    {
        var health = new ServerHealth();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(health.See(ServerHealth.SlowSeconds), Is.True);
            Assert.That(health.Runs, Is.False);
        }
    }

    [TestCase(ServerHealth.ErrorSeconds, true)]
    [TestCase(ServerHealth.ErrorSeconds + 0.1d, false)]
    public void ServerHealth_ErrorsWithinAMinute_BelongTogether(double last, bool broken)
    {
        var health = new ServerHealth();
        for (int i = 1; i < ServerHealth.MostErrors; i++)
        {
            health.Error(10d);
        }

        health.Error(last);
        Assert.That(health.Broken, Is.EqualTo(broken));
    }
}
