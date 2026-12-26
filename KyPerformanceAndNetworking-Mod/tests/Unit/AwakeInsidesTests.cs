// AwakeInsidesTests.cs - unit tests: the inside of a dungeon is sent while somebody is near its entrance (NET-30).

using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class AwakeInsidesTests
{
    [Test]
    public void OnePlayer_WakesHisZone_AndTheOnesBesideIt()
    {
        var insides = new AwakeInsides();
        Assert.That(insides.Players(new[] { (5, -3) }), Has.Count.EqualTo(9));
        Assert.That(insides.IsAwake(5, -3), Is.True);
        Assert.That(insides.IsAwake(6, -4), Is.True);
        Assert.That(insides.IsAwake(7, -3), Is.False);
    }

    [Test]
    public void AStep_TellsOnlyTheNewZones()
    {
        var insides = new AwakeInsides();
        insides.Players(new[] { (0, 0) });
        Assert.That(insides.Players(new[] { (0, 0) }), Is.Empty);
        var woken = insides.Players(new[] { (1, 0) }).OrderBy(zone => zone.Y).ToList();
        Assert.That(woken, Is.EqualTo(new[] { (2, -1), (2, 0), (2, 1) }));
        Assert.That(insides.IsAwake(-1, 0), Is.False);
    }

    [Test]
    public void AnotherPlayerNearIt_KeepsItAwake()
    {
        var insides = new AwakeInsides();
        insides.Players(new[] { (0, 0), (9, 9) });
        insides.Players(new[] { (4, 4), (9, 9) });
        Assert.That(insides.IsAwake(9, 8), Is.True);
        Assert.That(insides.IsAwake(0, 0), Is.False);
    }

    [Test]
    public void WithoutPlayers_EverythingIsQuiet()
    {
        var insides = new AwakeInsides();
        insides.Players(new[] { (0, 0) });
        Assert.That(insides.Players(new (int, int)[0]), Is.Empty);
        Assert.That(insides.Count, Is.Zero);
        insides.Players(new[] { (0, 0) });
        insides.Clear();
        Assert.That(insides.IsAwake(0, 0), Is.False);
    }
}
