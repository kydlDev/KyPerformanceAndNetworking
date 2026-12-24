// PathAheadTests.cs - unit tests: only a fast player is looked ahead for, never more than one zone (NET-02).

using System;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PathAheadTests
{
    [TestCase(0f, 0d)]
    [TestCase(7f, 0d)]
    [TestCase(12f, 18d)]
    [TestCase(55f, PathAhead.Zone)]
    [TestCase(500f, 0d, TestName = "Lead_ATeleportIsNoSpeed")]
    public void Lead_FollowsTheSpeed(float metresPerSecond, double expected)
    {
        var path = new PathAhead();
        path.See(100f, 100f, 0d);
        (float x, float z) = path.See(100f, 100f - metresPerSecond, 1d);
        Assert.That(Math.Abs(x), Is.LessThan(1e-3));
        Assert.That(-z, Is.EqualTo(expected).Within(1e-3));
    }

    [Test]
    public void Lead_EndsWhenThePlayerStops()
    {
        var path = new PathAhead();
        path.See(0f, 0f, 0d);
        path.See(12f, 0f, 1d);
        Assert.That(path.See(12f, 0f, 1.1d).X, Is.GreaterThan(0f));
        Assert.That(path.See(12f, 0f, 2d).X, Is.Zero);
    }
}
