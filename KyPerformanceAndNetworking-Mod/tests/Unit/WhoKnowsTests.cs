// WhoKnowsTests.cs - unit tests: a destroyed object is told to everybody who had it, and to nobody else (NET-43).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WhoKnowsTests
{
    [Test]
    public void APlayer_HearsOfWhatHeHad_AndOfWhatNobodyWroteDown()
    {
        var known = new WhoKnows<int>();
        known.Note(1, new[] { 10L, 20L });
        known.Note(2, new[] { 20L });
        known.Note(3, new long[0]);
        int[] gone = { 1, 2, 3, 4 };
        Assert.That(known.For(10L, gone), Is.EqualTo(new[] { 1, 4 }));
        Assert.That(known.For(20L, gone), Is.EqualTo(new[] { 1, 2, 4 }));
        Assert.That(known.For(30L, gone), Is.EqualTo(new[] { 4 }));
    }

    [Test]
    public void AfterClear_EverythingIsToldAgain()
    {
        var known = new WhoKnows<int>();
        known.Note(1, new long[0]);
        Assert.That(known.Count, Is.EqualTo(1));
        known.Clear();
        Assert.That(known.Count, Is.Zero);
        Assert.That(known.For(10L, new[] { 1 }), Is.EqualTo(new[] { 1 }));
    }
}
