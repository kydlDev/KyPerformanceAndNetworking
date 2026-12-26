// RoofRulesTests.cs - unit tests: roofs and floors keep the storm out, grates, beams and torches do not (REN-28).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RoofRulesTests
{
    [TestCase(false, false, 2f, 0.4f, 2f, true, Description = "a roof of the game")]
    [TestCase(false, false, 4f, 9f, 4f, true, Description = "a rock")]
    [TestCase(true, false, 2f, 0.13f, 2f, true, Description = "a floor of wood, the upper floor of most houses")]
    [TestCase(true, false, 1f, 0.13f, 1f, true, Description = "a small floor of wood")]
    [TestCase(true, true, 2f, 0.1f, 2f, false, Description = "a grate")]
    [TestCase(true, false, 2f, 0.4f, 0.4f, false, Description = "a beam")]
    [TestCase(true, false, 2f, 2f, 0.3f, false, Description = "a wall")]
    [TestCase(true, false, 0.2f, 1.5f, 0.2f, false, Description = "a torch")]
    public void Covers_RoofsAndFloorsOnly(bool leaks, bool grate, float x, float y, float z, bool expected)
    {
        Assert.That(RoofRules.Covers(leaks, grate, (x, y, z)), Is.EqualTo(expected));
    }
}
