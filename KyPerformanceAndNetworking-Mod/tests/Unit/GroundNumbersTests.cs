// GroundNumbersTests.cs - unit tests: digging in one place leaves the answers of all others alone (SIM-01).

using KyPerformanceAndNetworking.Features.Buildings.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class GroundNumbersTests
{
    private const float HalfTile = 32f;

    [Test]
    public void Raise_ChangesTheTileAndItsBorder_NothingElse()
    {
        var numbers = new GroundNumbers();
        int before = numbers.At(0f, 0f);
        int far = numbers.At(200f, 0f);
        numbers.Raise(0f, 0f, HalfTile);
        for (float at = -HalfTile - GroundNumbers.Margin; at <= HalfTile + GroundNumbers.Margin; at += 1f)
        {
            Assert.That(numbers.At(at, 0f), Is.Not.EqualTo(before), $"{at} m east");
            Assert.That(numbers.At(0f, at), Is.Not.EqualTo(before), $"{at} m north");
        }

        Assert.That(numbers.At(200f, 0f), Is.EqualTo(far));
        Assert.That(numbers.At(-200f, -200f), Is.EqualTo(far));
    }

    [Test]
    public void Raise_Twice_IsNoticedTwice()
    {
        var numbers = new GroundNumbers();
        numbers.Raise(64f, 0f, HalfTile);
        int first = numbers.At(64f, 0f);
        numbers.Raise(64f, 0f, HalfTile);
        Assert.That(numbers.At(64f, 0f), Is.Not.EqualTo(first));
    }

    [Test]
    public void Clear_VoidsEveryAnswer()
    {
        var numbers = new GroundNumbers();
        int untouched = numbers.At(500f, 0f);
        numbers.Raise(0f, 0f, HalfTile);
        int raised = numbers.At(0f, 0f);
        numbers.Clear();
        Assert.That(numbers.At(0f, 0f), Is.Not.EqualTo(raised));
        Assert.That(numbers.At(500f, 0f), Is.Not.EqualTo(untouched));
    }
}
