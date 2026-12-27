// WearStepTests.cs - unit tests: which look a piece shows with its health (REN-36).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WearStepTests
{
    [TestCase(100f, 100f, WearStep.New)]
    [TestCase(75f, 100f, WearStep.Worn)]
    [TestCase(26f, 100f, WearStep.Worn)]
    [TestCase(25f, 100f, WearStep.Broken)]
    [TestCase(0f, 100f, WearStep.Broken)]
    [TestCase(5f, 0f, WearStep.New)]
    public void Of_TheLimitsOfTheGame(float health, float full, int expected)
    {
        Assert.That(WearStep.Of(health, full), Is.EqualTo(expected));
    }
}
