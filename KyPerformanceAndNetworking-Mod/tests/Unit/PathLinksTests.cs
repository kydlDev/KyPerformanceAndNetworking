// PathLinksTests.cs - unit tests: unused pieces of the path map go sooner only when links run out (SIM-12).

using KyPerformanceAndNetworking.Features.Creatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PathLinksTests
{
    [TestCase(0, 30f)]
    [TestCase(40000, 30f)]
    [TestCase(50000, 18f)]
    [TestCase(60000, 6f)]
    [TestCase(65535, 6f)]
    public void Keep_GetsShorter_NearTheLimitOfTheEngine(int links, float expected)
    {
        Assert.That(PathLinks.Keep(links, 30f), Is.EqualTo(expected).Within(0.01f));
    }

    [Test]
    public void AShorterTimeOfTheGame_IsNeverMadeLonger()
    {
        Assert.That(PathLinks.Keep(65535, 4f), Is.EqualTo(4f));
    }
}
