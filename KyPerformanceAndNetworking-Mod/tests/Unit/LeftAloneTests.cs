// LeftAloneTests.cs - unit tests: kinds that another mod wants to be left to the game (FND-05).

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LeftAloneTests
{
    [TearDown]
    public void Clear()
    {
        LeftAlone.Clear();
    }

    [Test]
    public void OnlyNamedKinds_AreLeftAlone()
    {
        Assert.That(LeftAlone.Has(5), Is.False);
        LeftAlone.Add(5);
        LeftAlone.Add(5);
        Assert.That(LeftAlone.Has(5), Is.True);
        Assert.That(LeftAlone.Has(6), Is.False);
        Assert.That(LeftAlone.Count, Is.EqualTo(1));
    }
}
