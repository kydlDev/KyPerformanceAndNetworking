// DoorRestTests.cs - unit tests: only a door whose movement is over may rest (SIM-30).

using KyPerformanceAndNetworking.Features.Figures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class DoorRestTests
{
    [TestCase(false, true, false, 0.5f, 1.2f, true, Description = "opened a while ago")]
    [TestCase(false, true, false, 0.5f, 0.6f, false, Description = "still swings")]
    [TestCase(false, true, false, 0f, 0f, true, Description = "a pose without a movement")]
    [TestCase(true, true, false, 0.5f, 1.2f, false, Description = "goes to the other state")]
    [TestCase(false, false, false, 0.5f, 1.2f, false, Description = "its data says something else")]
    [TestCase(false, true, true, 2f, 9f, false, Description = "it moves all the time")]
    public void OnlyADoorThatStandsStill_Rests(bool changes, bool fits, bool loops, float length, float progress,
        bool rests)
    {
        Assert.That(DoorRest.StandsStill(changes, fits, loops, length, progress), Is.EqualTo(rests));
    }
}
