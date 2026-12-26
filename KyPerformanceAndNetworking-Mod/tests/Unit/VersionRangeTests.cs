// VersionRangeTests.cs - unit tests: versions with the same first number play together, others do not (D-030).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class VersionRangeTests
{
    [TestCase("1.0.0", "1.0.0", true)]
    [TestCase("1.0.0", "1.0.7", true, Description = "another patch")]
    [TestCase("1.9.3", "1.2.0", true, Description = "another minor")]
    [TestCase("1.9.3", "2.0.0", false, Description = "another major")]
    [TestCase("1.0.0", "10.0.0", false, Description = "not compared as text")]
    public void SameFirstNumber_PlaysTogether_WhicheverIsTheServer(string one, string other, bool together)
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
