// KeepRulesTests.cs - unit tests: what stays at a border, and what never does (STR-04).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class KeepRulesTests
{
    [TestCase(true, 0f, 0f, 0, false, true)]
    [TestCase(true, KeepRules.Seconds - 0.1f, KeepRules.Metres - 1f, 0, false, true)]
    [TestCase(true, KeepRules.Seconds, 0f, 0, false, false)]
    [TestCase(true, 1.5f, KeepRules.Metres, 0, false, false, Description = "he travels on")]
    [TestCase(false, 0f, 0f, 0, false, false)]
    [TestCase(true, 0f, 0f, KeepRules.Most, false, false)]
    [TestCase(true, 0f, 0f, 0, true, false)]
    public void Keeps_OnlyStillThingsForAShortTimeAndWay(bool still, float seconds, float metres, int kept,
        bool loading, bool keeps)
    {
        Assert.That(KeepRules.Keeps(still, seconds, metres, kept, loading), Is.EqualTo(keeps));
    }
}
