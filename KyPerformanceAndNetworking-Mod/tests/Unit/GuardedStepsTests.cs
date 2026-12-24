// GuardedStepsTests.cs - unit tests: whose errors are caught, and never around stored data (FND-15).

using System.Linq;
using KyPerformanceAndNetworking.Features.GameStart.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class GuardedStepsTests
{
    private const string Own = "com.kydldev.KyPerformanceAndNetworking";

    [TestCase("some.other.mod", "Postfix", true)]
    [TestCase("some.other.mod", "SaveWorldPostfix", false)]
    [TestCase("some.other.mod", "loadData", false)]
    [TestCase(Own, "Postfix", false)]
    [TestCase(Own + ".FND-15", "Postfix", false)]
    public void MayGuard_OthersOnly_NeverStoredData(string owner, string step, bool expected)
    {
        Assert.That(GuardedSteps.MayGuard(owner, Own, step), Is.EqualTo(expected));
    }

    [Test]
    public void Places_NothingThatSaves()
    {
        Assert.That(GuardedSteps.Places.Where(place => place.Contains("Save") || place.Contains("Load")), Is.Empty);
    }
}
