// FarRingsTests.cs - unit tests: which zones belong to the far view (REN-18).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.FarView.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: which zones belong to the far view (REN-18).</summary>
[TestFixture]
internal sealed class FarRingsTests
{
    [Test]
    public void Around_LeavesOutWhatTheGameMakes_AndBeginsNear()
    {
        List<(int X, int Y)> zones = FarRings.Around(10, -3, 2, 4);
        Assert.That(zones, Is.Unique);
        Assert.That(zones.Any(one => Math.Abs(one.X - 10) <= 2 && Math.Abs(one.Y + 3) <= 2), Is.False);
        Assert.That(zones.All(one => (one.X - 10) * (one.X - 10) + (one.Y + 3) * (one.Y + 3) <= 16), Is.True);
        Assert.That(zones[0].X == 10 || zones[0].Y == -3, Is.True);
        Assert.That(FarRings.Around(0, 0, 8, 8), Is.Empty);
    }

    [TestCase(5, 1d, true)]
    [TestCase(0, 1d, false)]
    [TestCase(5, 11d, false)]
    public void Stays_UntilTheRealThingsAreThere(int missing, double seconds, bool expected)
    {
        Assert.That(FarRings.Stays(missing, seconds), Is.EqualTo(expected));
    }
}
