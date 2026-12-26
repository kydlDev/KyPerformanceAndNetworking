// PlaceNewsTests.cs - unit tests: a jump is told at once, walking waits for the game's own report (NET-29).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PlaceNewsTests
{
    [TestCase(0f, false)]
    [TestCase(20f, false)]
    [TestCase(127f, false)]
    [TestCase(PlaceNews.FarMetres, true)]
    [TestCase(5000f, true)]
    public void TellsNow_OnlyAfterAJump(float metres, bool expected)
    {
        Assert.That(PlaceNews.TellsNow(metres), Is.EqualTo(expected));
    }
}
