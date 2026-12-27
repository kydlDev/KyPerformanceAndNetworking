// CreationPaceTests.cs - unit tests: objects are created by time, never slower than the game (STR-02).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CreationPaceTests
{
    [Test]
    public void Allowed_NothingMeasured_IsTheGamesNumber()
    {
        Assert.That(new CreationPace().Allowed(10, CreationPace.PlayBudgetMs, false), Is.EqualTo(10));
        Assert.That(new CreationPace().Allowed(100, CreationPace.LoadingBudgetMs, true), Is.EqualTo(100));
    }

    [TestCase(0.1d, false, 40)]
    [TestCase(0.01d, false, CreationPace.MostInPlay)]
    [TestCase(5d, false, 10)]
    [TestCase(0.1d, true, 1200)]
    [TestCase(0.01d, true, CreationPace.MostLoading)]
    [TestCase(5d, true, 100)]
    public void Allowed_FollowsTheCost(double costMs, bool loading, int expected)
    {
        var pace = new CreationPace();
        pace.Learn(10, costMs * 10);
        double budget = loading ? CreationPace.LoadingBudgetMs : CreationPace.PlayBudgetMs;
        Assert.That(pace.Allowed(loading ? 100 : 10, budget, loading), Is.EqualTo(expected).Within(1));
    }

    [Test]
    public void Learn_FollowsSlowlyAndIgnoresTinySamples()
    {
        var pace = new CreationPace();
        Assert.That(pace.Learn(4, 100d), Is.Zero);
        Assert.That(pace.Learn(5, 0d), Is.Zero);
        Assert.That(pace.Learn(5, 5d), Is.EqualTo(1d).Within(1e-9));
        Assert.That(pace.Learn(10, 20d), Is.EqualTo(1.2d).Within(1e-9));
        pace.Clear();
        Assert.That(pace.CostMs, Is.Zero);
    }

    [TestCase(0, CreationPace.PlayBudgetMs)]
    [TestCase(CreationPace.City / 2, (CreationPace.PlayBudgetMs + CreationPace.CityBudgetMs) / 2d)]
    [TestCase(100000, CreationPace.CityBudgetMs)]
    public void TimeFor_MoreForACity(int waiting, double expected)
    {
        Assert.That(CreationPace.TimeFor(waiting, 0, CreationPace.Nearest, false), Is.EqualTo(expected).Within(1e-9));
        Assert.That(CreationPace.TimeFor(waiting, CreationPace.Nearest, CreationPace.Nearest, false),
            Is.EqualTo(CreationPace.PlayBudgetMs), "the nearest ones are there");
        Assert.That(CreationPace.TimeFor(1, CreationPace.Nearest, CreationPace.Nearest, true),
            Is.EqualTo(CreationPace.CityBudgetMs), "something is missing right beside the player");
    }

    [TestCase(9, 99d, true, Description = "never less than the game")]
    [TestCase(10, 3.9d, true)]
    [TestCase(10, 4d, false, Description = "the time is over, also when three hundred would be one in a hundred")]
    public void MayGoOn_ByTime(int created, double spent, bool expected)
    {
        Assert.That(CreationPace.MayGoOn(created, 10, spent, 4d), Is.EqualTo(expected));
    }
}
