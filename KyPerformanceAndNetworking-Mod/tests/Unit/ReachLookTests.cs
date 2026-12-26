// ReachLookTests.cs - unit tests: the look for what is out of reach is shared out over runs (STR-03).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ReachLookTests
{
    [Test]
    public void LookUntil_ReachesTheEndInParts()
    {
        const int count = 117000;
        int runs = 0;
        for (int looked = 0; looked < count; looked = WorkLimit.LookUntil(looked, count, false))
        {
            runs++;
            Assert.That(runs, Is.LessThan(100));
        }

        Assert.That(runs, Is.EqualTo(30));
        Assert.That(WorkLimit.LookUntil(0, count, true), Is.EqualTo(count));
        Assert.That(WorkLimit.LookUntil(0, 100, false), Is.EqualTo(100));
    }

    [TestCase(0, true)]
    [TestCase(KeepRules.Most, false, Description = "he left a large base")]
    public void MayKeep_NotWhenVeryMuchIsOutOfReach(int outOfReach, bool expected)
    {
        Assert.That(KeepRules.MayKeep(outOfReach), Is.EqualTo(expected));
    }
}
