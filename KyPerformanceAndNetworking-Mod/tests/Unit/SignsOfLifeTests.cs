// SignsOfLifeTests.cs - unit tests: any arriving data shows that the other side is there (NET-24).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SignsOfLifeTests
{
    [Test]
    public void Heard_OnlyWhenSomethingArrivedSinceTheLastQuestion()
    {
        var life = new SignsOfLife<object>();
        var one = new object();
        Assert.That(life.Heard(one, 5), Is.False);
        Assert.That(life.Heard(one, 5), Is.False);
        Assert.That(life.Heard(one, 6), Is.True);
        Assert.That(life.Heard(one, 6), Is.False);
        Assert.That(life.Heard(new object(), 9), Is.False);
        life.Clear();
        Assert.That(life.Heard(one, 7), Is.False);
    }
}
