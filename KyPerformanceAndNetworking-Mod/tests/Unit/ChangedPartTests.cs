// ChangedPartTests.cs - unit tests: exactly the changed part of a picture is sent (REN-30).

using KyPerformanceAndNetworking.Features.Panels.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ChangedPartTests
{
    [Test]
    public void Nothing_DoesNotPay()
    {
        var part = new ChangedPart();
        Assert.That(part.Pays(2048, 2048), Is.False);
        Assert.That(part.Wide, Is.Zero);
        Assert.That(part.High, Is.Zero);
    }

    [Test]
    public void Points_MakeTheSmallestPart()
    {
        var part = new ChangedPart();
        part.Add(10, 30);
        part.Add(14, 25);
        Assert.That((part.Left, part.Bottom, part.Wide, part.High), Is.EqualTo((10, 25, 5, 6)));
        Assert.That(part.Pays(2048, 2048), Is.True);
    }

    [Test]
    public void MostOfThePicture_GoesInOnePiece()
    {
        var part = new ChangedPart();
        part.Add(0, 0);
        part.Add(1500, 1500);
        Assert.That(part.Pays(2048, 2048), Is.False);
    }

    [Test]
    public void Clear_BeginsAgain()
    {
        var part = new ChangedPart();
        part.Add(3, 3);
        part.Clear();
        part.Add(100, 100);
        Assert.That((part.Left, part.Bottom, part.Wide, part.High), Is.EqualTo((100, 100, 1, 1)));
    }
}
