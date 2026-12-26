// OccupiedZonesTests.cs - unit tests: only "in use" is remembered, and only for a second (STR-05).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class OccupiedZonesTests
{
    [Test]
    public void IsInUse_NobodyLooked()
    {
        Assert.That(new OccupiedZones<int>().IsInUse(1, 0d), Is.False);
    }

    [Test]
    public void InUse_IsBelievedForASecond()
    {
        var zones = new OccupiedZones<int>();
        zones.Saw(1, true, 5d);
        Assert.That(zones.IsInUse(1, 5.9d), Is.True);
        Assert.That(zones.IsInUse(1, 6d), Is.False);
        Assert.That(zones.IsInUse(1, 4d), Is.False);
        Assert.That(zones.IsInUse(2, 5.1d), Is.False);
    }

    [Test]
    public void Empty_IsNeverRemembered()
    {
        var zones = new OccupiedZones<int>();
        zones.Saw(1, true, 5d);
        zones.Saw(1, false, 5.1d);
        Assert.That(zones.IsInUse(1, 5.2d), Is.False);
    }

    [Test]
    public void Clear_ForgetsEverything()
    {
        var zones = new OccupiedZones<int>();
        zones.Saw(1, true, 5d);
        zones.Clear();
        Assert.That(zones.IsInUse(1, 5d), Is.False);
    }
}
