// ArrivalRulesTests.cs - unit tests: when a loading screen may end (STR-17).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ArrivalRulesTests
{
    [TestCase(false, 9, 0, false)]
    [TestCase(true, 4, 5000, false)]
    [TestCase(true, 5, 5000, true)]
    [TestCase(true, 2, 30000, false)]
    [TestCase(true, 3, 30000, true)]
    public void NearIsThere_FarThingsMayStillBeMissing(bool knowsAll, int firstRing, int standing, bool there)
    {
        Assert.That(ArrivalRules.NearIsThere(knowsAll, firstRing, standing), Is.EqualTo(there));
    }

    [TestCase(3d, true, true, 0d, true)]
    [TestCase(2d, true, true, 9d, false)]
    [TestCase(7d, false, true, 9d, false)]
    [TestCase(3d, true, false, 9d, false)]
    [TestCase(5d, true, false, 1d, false)]
    [TestCase(5d, true, false, 2d, true)]
    public void MayEnd_OnlyWhenEverythingIsThere(double waited, bool ground, bool known, double quiet, bool ends)
    {
        Assert.That(ArrivalRules.MayEnd(waited, ground, known, quiet), Is.EqualTo(ends));
    }
}
