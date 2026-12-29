// WaterAndTextureTests.cs - unit tests: which water is equal, and which textures have no hole (REN-24, REN-25).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: which water is equal, and which textures have no hole (REN-24, REN-25).</summary>
[TestFixture]
internal sealed class WaterAndTextureTests
{
    [Test]
    public void WaterKind_IsTheSame_OnlyWhenNothingDiffers()
    {
        string sea = WaterKind.Of("water", new[] { 1f, 1f, 1f, 1f }, true);
        Assert.That(WaterKind.Of("water", new[] { 1f, 1f, 1f, 1f }, true), Is.EqualTo(sea));
        string[] all =
        {
            sea,
            WaterKind.Of("lake", new[] { 1f, 1f, 1f, 1f }, true),
            WaterKind.Of("water", new[] { 1f, 1f, 1f, 1f }, false),
            WaterKind.Of("water", new[] { 1f, 1f, 1f, 0.9999999f }, true),
            WaterKind.Of("water", new[] { 0.9999999f, 1f, 1f, 1f }, true)
        };
        Assert.That(all, Is.Unique);
    }

    [Test]
    public void Lowest_LooksOnlyAtAlpha()
    {
        Assert.That(SolidRules.Lowest(new byte[] { 0, 0, 0, 255, 1, 2, 3, 130 }), Is.EqualTo(130));
        Assert.That(SolidRules.Lowest(new byte[] { 9, 9, 9, 0, 9, 9, 9, 255 }), Is.EqualTo(0));
    }

    [TestCase(255, 1f, 0.5f, true)]
    [TestCase(130, 1f, 0.5f, true)]
    [TestCase(128, 1f, 0.5f, false)]
    [TestCase(0, 1f, 0.5f, false)]
    [TestCase(255, 0.4f, 0.5f, false)]
    [TestCase(255, 1f, 1f, false)]
    public void IsFull_LeavesADoubtfulTextureAlone(int lowest, float colour, float limit, bool expected)
    {
        Assert.That(SolidRules.IsFull((byte)lowest, colour, limit), Is.EqualTo(expected));
    }
}
