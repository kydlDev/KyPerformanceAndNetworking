// FivePartsTests.cs - unit tests: the word of a server, waiting lines of the log, faster sails (OWN-17, FND-14,
// EXT-04).

using System.Linq;
using System.Threading.Tasks;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using KyPerformanceAndNetworking.Features.LogLines.Domain;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: the word of a server, waiting lines of the log, faster sails.</summary>
[TestFixture]
internal sealed class FivePartsTests
{
    [Test]
    public void Lease_CountsThreePauses_AndEndsWithTheServersNo()
    {
        var lease = new Lease();
        Assert.That(lease.Counts(0d), Is.False);
        lease.Heard(true, 100d);
        Assert.That(lease.Counts(114.9d), Is.True);
        Assert.That(lease.Counts(115d), Is.False);
        lease.Heard(true, 120d);
        lease.Heard(false, 121d);
        Assert.That(lease.Counts(121d), Is.False);
    }

    [Test]
    public void LineQueue_KeepsTheOrder_AndLosesNothing()
    {
        var queue = new LineQueue();
        queue.Add("a");
        queue.Add("b");
        Assert.That(queue.Take(), Is.EqualTo(new[] { "a", "b" }));
        Assert.That(queue.Take(), Is.Empty);
        Parallel.For(0, 4, side => Enumerable.Range(0, 1000).ToList().ForEach(i => queue.Add($"{side}/{i}")));
        Assert.That(queue.Take().Distinct().Count(), Is.EqualTo(4000));
    }

    [Test]
    public void ShipPace_RisesSlowly_AndGoesBackWhenTheLandIsMissing()
    {
        var pace = new ShipPace();
        Assert.That(pace.Next(true, 1f), Is.EqualTo(1.25f).Within(0.001f));
        Assert.That(pace.Next(true, 10f), Is.EqualTo(ShipPace.Most));
        Assert.That(pace.Next(false, 1f), Is.EqualTo(1.25f).Within(0.001f));
        Assert.That(pace.Next(false, 10f), Is.EqualTo(1f));
    }
}
