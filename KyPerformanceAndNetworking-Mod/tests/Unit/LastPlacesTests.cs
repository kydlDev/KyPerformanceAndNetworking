// LastPlacesTests.cs - unit tests: after a jump a player counts at both places for a moment (NET-14).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LastPlacesTests
{
    [Test]
    public void Walking_IsNoJump()
    {
        var places = new LastPlaces();
        Assert.That(places.CameFrom(1, 0, 0, 0d, out _, out _), Is.False);
        Assert.That(places.CameFrom(1, 2, -1, 1d, out _, out _), Is.False);
    }

    [Test]
    public void Jump_CountsAtBothPlaces_ForAMoment()
    {
        var places = new LastPlaces();
        places.CameFrom(1, 5, 6, 0d, out _, out _);
        Assert.That(places.CameFrom(1, 50, 6, 1d, out int x, out int y), Is.True);
        Assert.That((x, y), Is.EqualTo((5, 6)));
        Assert.That(places.CameFrom(1, 51, 6, 10d, out x, out _), Is.True);
        Assert.That(x, Is.EqualTo(5));
        Assert.That(places.CameFrom(1, 51, 6, 11d, out _, out _), Is.False);
        Assert.That(places.CameFrom(2, 0, 0, 1d, out _, out _), Is.False);
        places.Clear();
        Assert.That(places.CameFrom(1, 0, 0, 2d, out _, out _), Is.False);
    }
}
