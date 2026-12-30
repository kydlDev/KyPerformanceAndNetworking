// SettingSectionsTests.cs - unit tests of the places settings had before the categories were split.

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SettingSectionsTests
{
    [TestCase("Weather", "Drawing")]
    [TestCase("Lights And Fires", "Drawing")]
    [TestCase("Drawing Experiments", "Drawing")]
    [TestCase("General Experiments", "General")]
    [TestCase("Drawing", null)]
    [TestCase("Multiplayer", null)]
    public void Before_NamesTheOldCategory(string section, string old)
    {
        Assert.That(SettingSections.Before(section), Is.EqualTo(old));
    }
}
