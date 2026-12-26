// GarbagePartsTests.cs - unit tests: after waiting there is one collection, not one after the other (SAV-12).

using KyPerformanceAndNetworking.Features.Memory.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

[TestFixture]
public class GarbagePartsTests
{
    private const long Limit = 768L << 20;

    [TestCase(true, 5, 5, true, Description = "in the middle of a collection")]
    [TestCase(true, 5, 6, false, Description = "one is finished, the engine would begin the next")]
    [TestCase(false, 5, 6, false)]
    [TestCase(false, 5, 5, false)]
    public void AfterOneCollection_NothingIsLeft(bool engineHasMore, int before, int after, bool expected)
    {
        Assert.That(GarbageTiming.HasMore(engineHasMore, before, after), Is.EqualTo(expected));
    }

    [Test]
    public void TheWayBackToWaiting_TakesOneCollection()
    {
        var timing = new GarbageTiming(Limit, Limit);
        Assert.That(timing.Next(false, false, false, 0L, false, 1d), Is.EqualTo(GarbageStep.Hold));
        Assert.That(timing.Next(false, false, false, Limit, false, 60d), Is.EqualTo(GarbageStep.Part));
        int finished = 0, parts = 0;
        bool more = true;
        for (int frame = 1; frame <= 300; frame++)
        {
            GarbageStep step = timing.Next(false, false, false, Limit, more, 60d + frame / 100d);

            // as in Garbage.Do: an engine that always says that there is more, and ends a collection between two frames
            bool part = GarbageTiming.HasMore(step == GarbageStep.Part, 0, finished);
            parts += part ? 1 : 0;
            more = GarbageTiming.HasMore(part, 0, finished);
            finished += part && parts % 20 == 0 ? 1 : 0;
        }

        Assert.That((finished, parts), Is.EqualTo((1, 20)));
        Assert.That(timing.Next(false, false, false, Limit, false, 63.1d), Is.EqualTo(GarbageStep.Hold));
    }
}
