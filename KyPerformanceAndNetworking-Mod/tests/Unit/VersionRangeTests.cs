// VersionRangeTests.cs - unit tests: only the last number of the version may differ (D-031).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class VersionRangeTests
{
    [TestCase("1.0.0", "1.0.0", true)]
    [TestCase("1.0.0", "1.0.7", true, Description = "another patch")]
    [TestCase("1.9.3", "1.2.0", false, Description = "an older minor")]
    [TestCase("1.2.9", "1.3.0", false, Description = "a newer minor")]
    [TestCase("1.2.9", "1.2.10", true, Description = "not compared as text")]
    [TestCase("1.9.3", "2.0.0", false, Description = "another major")]
    [TestCase("1.0.0", "10.0.0", false, Description = "not compared as text")]
    public void OnlyTheLastNumber_MayDiffer_WhicheverIsTheServer(string one, string other, bool together)
    {
        Assert.That(Accepts(one, other) && Accepts(other, one), Is.EqualTo(together));
    }

    [Test]
    public void AVersionThatIsNoNumber_OnlyFitsItself()
    {
        Assert.That(VersionRange.Oldest("test"), Is.EqualTo("test"));
    }

    // the check of KydlCore on each side: the version of the other one is not below what this side asks for
    private static bool Accepts(string own, string theirs)
    {
        return new Version(theirs) >= new Version(VersionRange.Oldest(own));
    }
}
