// CopyRulesTests.cs - unit tests: which equal parts are drawn as copies (REN-22).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: which equal parts are drawn as copies (REN-22).</summary>
[TestFixture]
internal sealed class CopyRulesTests
{
    [TestCase(24, 100, false)]
    [TestCase(490, 3, false)]
    [TestCase(490, 8, false)]
    [TestCase(490, 9, true)]
    [TestCase(5000, 4, true)]
    [TestCase(int.MaxValue, 4, true)]
    public void IsWorthIt_OnlyHeavyModels_ThatStandThereOften(int points, int copies, bool expected)
    {
        Assert.That(CopyRules.IsWorthIt(points, copies), Is.EqualTo(expected));
    }

    [TestCase(1, new[] { 1 })]
    [TestCase(511, new[] { 511 })]
    [TestCase(1100, new[] { 511, 511, 78 })]
    public void Orders_DrawEachCopyOnce(int copies, int[] expected)
    {
        int drawn = 0;
        foreach (int order in expected)
        {
            int now = CopyRules.InOrder(copies, drawn);
            Assert.That(now, Is.EqualTo(order));
            drawn += now;
        }

        Assert.That(drawn, Is.EqualTo(copies));
    }
}
