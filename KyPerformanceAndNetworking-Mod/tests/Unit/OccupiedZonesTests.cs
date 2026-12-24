// OccupiedZonesTests.cs - unit tests: a zone is only called empty by a look at the scene in this very frame (STR-05).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class OccupiedZonesTests
{
    [Test]
    public void NeedsWalk_AtFirst()
    {
        Assert.That(new OccupiedZones<int>().NeedsWalk(1, 1, 0d), Is.True);
    }

    [Test]
    public void SameFrame_AnswersEveryZone()
    {
        OccupiedZones<int> zones = Walked();
        Assert.That(zones.NeedsWalk(1, 10, 5d), Is.False);
        Assert.That(zones.NeedsWalk(2, 10, 5d), Is.False);
        Assert.That(zones.Holds(1), Is.True);
        Assert.That(zones.Holds(2), Is.False);
    }

    [Test]
    public void LaterFrame_InUseIsBelievedForASecond_EmptyNever()
    {
        OccupiedZones<int> zones = Walked();
        Assert.That(zones.NeedsWalk(1, 11, 5.9d), Is.False);
        Assert.That(zones.NeedsWalk(2, 11, 5.1d), Is.True);
        Assert.That(zones.NeedsWalk(1, 12, 6d), Is.True);
        Assert.That(zones.NeedsWalk(1, 12, 4d), Is.True);
    }

    [Test]
    public void BeginAndClear_ForgetEverything()
    {
        OccupiedZones<int> zones = Walked();
        zones.Begin(11, 5.5d);
        Assert.That(zones.Holds(1), Is.False);
        zones.Clear();
        Assert.That(zones.NeedsWalk(1, 11, 5.5d), Is.True);
    }

    private static OccupiedZones<int> Walked()
    {
        var zones = new OccupiedZones<int>();
        zones.Begin(10, 5d);
        zones.Add(1);
        return zones;
    }
}
