// HelperCountTests.cs - unit tests: weak PCs keep their cores for the game, strong ones help (FND-07).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HelperCountTests
{
    [TestCase(2, 0)]
    [TestCase(4, 0, Description = "the game and the graphics driver need them")]
    [TestCase(6, 1)]
    [TestCase(8, 2)]
    [TestCase(16, HelperCount.Most)]
    [TestCase(64, HelperCount.Most)]
    public void Of_NeverTakesTheCoresTheGameNeeds(int cores, int expected)
    {
        Assert.That(HelperCount.Of(cores), Is.EqualTo(expected));
    }
}
