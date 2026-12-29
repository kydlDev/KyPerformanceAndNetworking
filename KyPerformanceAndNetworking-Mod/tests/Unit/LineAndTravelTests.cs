// LineAndTravelTests.cs - unit tests: a model of a bad line with a queue behind it, and checks by travel (T-301,
// FND-17).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: a model of a bad line, and checks by travel (T-301, FND-17).</summary>
[TestFixture]
internal sealed class LineAndTravelTests
{
    [Test]
    public void AGoodLine_OnlyDelays()
    {
        var line = new LineModel(40d, 0d, 0d, 0d, 1);
        Assert.That(line.ArrivesAt(1000d, 500), Is.EqualTo(1040d));
        Assert.That(line.ArrivesAt(1010d, 500000), Is.EqualTo(1050d));
    }

    [Test]
    public void ALimit_LetsPacketsWaitBehindEachOther()
    {
        var line = new LineModel(10d, 0d, 0d, 1000d, 1);
        Assert.That(line.ArrivesAt(0d, 500), Is.EqualTo(510d));
        Assert.That(line.ArrivesAt(0d, 500), Is.EqualTo(1010d));
        Assert.That(line.ArrivesAt(5000d, 100), Is.EqualTo(5110d));
    }

    [Test]
    public void ALostPacket_HoldsUpEverythingBehindIt_AndNothingIsOutOfOrder()
    {
        var line = new LineModel(50d, 20d, 5d, 0d, 3);
        double[] times = Enumerable.Range(0, 2000).Select(i => line.ArrivesAt(i * 20d, 100)).ToArray();
        Assert.That(times, Is.Ordered);
        double[] waits = times.Select((at, i) => at - i * 20d).ToArray();
        Assert.That(waits.Min(), Is.GreaterThanOrEqualTo(50d));
        Assert.That(waits.Count(one => one > 70d), Is.InRange(100, 1000), "5 percent lost, and those behind them " +
                                                                          "wait too");
        var again = new LineModel(50d, 20d, 5d, 0d, 3);
        Assert.That(Enumerable.Range(0, 2000).Select(i => again.ArrivesAt(i * 20d, 100)), Is.EqualTo(times));
    }

    [Test]
    public void Travel_StandingStill_NothingIsDue()
    {
        var queue = new TravelQueue<string>();
        queue.Add("near", 3d);
        queue.Add("far", 30d);
        Assert.That(queue.Go(0d), Is.Empty);
        Assert.That(queue.Go(2.9d), Is.Empty);
        Assert.That(queue.Go(0.2d), Is.EqualTo(new[] { "near" }));
        queue.Add("again", 5d);
        Assert.That(queue.Go(5d), Is.EqualTo(new[] { "again" }));
        Assert.That(queue.Count, Is.EqualTo(1));
        Assert.That(queue.Go(100d), Is.EqualTo(new[] { "far" }));
    }

    [Test]
    public void Travel_NothingIsAskedTooLate()
    {
        var queue = new TravelQueue<double>();
        double[] ways = { 0d, 0.4d, 1d, 7.7d, 12.3d, 12.9d };
        ways.ToList().ForEach(way => queue.Add(way, way));
        var seen = new HashSet<double>();
        for (double gone = 0.25d; gone < 20d; gone += 0.25d)
        {
            seen.UnionWith(queue.Go(0.25d));
            Assert.That(ways.Where(way => way < gone).All(seen.Contains), Is.True, $"after {gone} m");
        }
    }
}
