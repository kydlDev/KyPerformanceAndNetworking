// FixRulesTests.cs - unit tests of the fixes: broken health values and the length of the night (FIX-05, FIX-13).

using KyPerformanceAndNetworking.Features.Fixes.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FixRulesTests
{
    private const float Broken = float.NaN;
    private const float GameStep = 0.02f;

    [TestCase(12f, 30f, 100f, false, 12f)]
    [TestCase(Broken, 30f, 100f, false, 30f)]
    [TestCase(Broken, 30f, 100f, true, 30f)]
    [TestCase(Broken, Broken, 100f, false, 0f)]
    [TestCase(Broken, Broken, 100f, true, 100f)]
    [TestCase(Broken, Broken, Broken, true, 1f)]
    public void Usable_IsAlwaysANumber(float wanted, float current, float most, bool player, float expected)
    {
        Assert.That(HealthRules.Usable(wanted, current, most, player), Is.EqualTo(expected));
    }

    [TestCase(10)]
    [TestCase(30)]
    [TestCase(50)]
    public void Take_AddsUpToTheRealTime_AtAnyFrameRate(int callsPerSecond)
    {
        var step = new RealTimeStep();
        step.Take(100d, GameStep);
        double sum = 0d;
        for (int i = 1; i <= 12 * callsPerSecond; i++)
        {
            sum += step.Take(100d + (double)i / callsPerSecond, GameStep);
        }

        Assert.That(sum, Is.EqualTo(12d).Within(1e-3));
    }

    [Test]
    public void Take_AtFirstAndAfterAPause_IsTheGamesStep()
    {
        var step = new RealTimeStep();
        Assert.That(step.Take(5d, GameStep), Is.EqualTo(GameStep));
        Assert.That(step.Take(6.5d, GameStep), Is.EqualTo(GameStep));
        Assert.That(step.Take(6.6d, GameStep), Is.EqualTo(0.1f).Within(1e-6f));
        step.Clear();
        Assert.That(step.Take(6.7d, GameStep), Is.EqualTo(GameStep));
    }
}
