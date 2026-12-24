// WholeDepositTests.cs - unit tests: a whole deposit costs what it costs by hand, and no ore is lost (EXT-02).

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.Mining.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WholeDepositTests
{
    [TestCase(50f, 18f, 3)]
    [TestCase(54f, 18f, 3)]
    [TestCase(0.1f, 18f, 1)]
    [TestCase(0f, 18f, 0)]
    [TestCase(-5f, 18f, 0)]
    [TestCase(50f, 0f, 0)]
    public void HitsFor_AsByHand(float health, float damage, int expected)
    {
        Assert.That(SwingToll.HitsFor(health, damage), Is.EqualTo(expected));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(7)]
    public void Pay_TogetherTheSwingsByHand(int partsPerSwing)
    {
        var random = new Random(partsPerSwing);
        var toll = new SwingToll(partsPerSwing);
        int[] hits = Enumerable.Range(0, 100).Select(_ => random.Next(1, 5)).ToArray();
        int paid = hits.Sum(one => toll.Pay(one)) + toll.Rest();
        Assert.That(paid, Is.EqualTo((int)Math.Ceiling(hits.Sum() / (double)partsPerSwing)));
        Assert.That(toll.Rest(), Is.Zero, "nothing is paid twice");
    }

    [Test]
    public void Pay_ASwingWithoutParts_CountsAsOne()
    {
        Assert.That(new SwingToll(0).Pay(4), Is.EqualTo(4));
    }

    [TestCase(0, 30, 0)]
    [TestCase(1, 30, 1)]
    [TestCase(30, 30, 1)]
    [TestCase(31, 30, 2)]
    [TestCase(95, 30, 4)]
    [TestCase(3, 1, 3)]
    [TestCase(3, 0, 3)]
    public void Stacks_AllOre_FewStacks(int amount, int most, int stacks)
    {
        Assert.That(OreStacks.Of(amount, most), Has.Count.EqualTo(stacks));
        Assert.That(OreStacks.Of(amount, most).Sum(), Is.EqualTo(amount));
    }
}
