// SaveShareTests.cs - unit tests: a save of nearly everything is left to the game (SAV-01).

using KyPerformanceAndNetworking.Features.Saving.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SaveShareTests
{
    [TestCase(0, 100000, true, Description = "nothing changed")]
    [TestCase(5000, 100000, true, Description = "a few areas")]
    [TestCase(70000, 100000, false, Description = "most of the world")]
    [TestCase(100000, 100000, false, Description = "the first save")]
    [TestCase(0, 0, false, Description = "an empty world")]
    public void OnlyAPartOfTheWorld_IsCopiedOneByOne(int written, int all, bool worthIt)
    {
        Assert.That(SaveShare.IsWorthIt(written, all), Is.EqualTo(worthIt));
    }
}
