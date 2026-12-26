// FlakeSizeTests.cs - unit tests: a flake comes back with its old size when it leaves a house (REN-28).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FlakeSizeTests
{
    [TestCase(0.02f, Description = "a small flake")]
    [TestCase(0.37f)]
    [TestCase(150f, Description = "a cloud of the storm")]
    public void Flake_IsGoneInTheHouseAndBackOutside(float size)
    {
        float inside = size * FlakeSize.Factor(size, true);
        Assert.That(FlakeSize.IsHidden(size), Is.False);
        Assert.That(FlakeSize.IsHidden(inside), Is.True);
        Assert.That(FlakeSize.Real(inside), Is.EqualTo(size));
        Assert.That(FlakeSize.Factor(inside, true), Is.EqualTo(1f));
        Assert.That(inside * FlakeSize.Factor(inside, false), Is.EqualTo(size));
        Assert.That(FlakeSize.Factor(size, false), Is.EqualTo(1f));
    }
}
