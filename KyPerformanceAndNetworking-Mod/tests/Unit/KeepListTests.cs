// KeepListTests.cs - unit tests: a base the player has left does not stay in memory (SAV-16).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class KeepListTests
{
    [TestCase(117000, 0, 5f, true, Description = "he left the base")]
    [TestCase(117000, 100000, 5f, false, Description = "most of them are really kept")]
    [TestCase(117000, 0, 1f, false, Description = "it was cleaned a moment ago")]
    [TestCase(900, 0, 5f, false, Description = "a few do no harm")]
    public void IsDue_WhenFarMoreAreKnownThanKept(int known, int kept, float passed, bool expected)
    {
        Assert.That(KeepList.IsDue(known, kept, passed), Is.EqualTo(expected));
    }
}
