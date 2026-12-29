// MeshRulesTests.cs - unit tests: on which PC far pieces may stay a mesh only (REN-17).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: on which PC far pieces may stay a mesh only (REN-17).</summary>
[TestFixture]
internal sealed class MeshRulesTests
{
    [TestCase(false, false, 1, true)]
    [TestCase(false, true, 0, true)]
    [TestCase(false, true, 1, false)]
    [TestCase(true, true, 0, false)]
    public void MayRun_ForAGuest_AndForAHostAlone(bool dedicated, bool host, int guests, bool expected)
    {
        Assert.That(MeshRules.MayRun(dedicated, host, guests), Is.EqualTo(expected));
    }
}
