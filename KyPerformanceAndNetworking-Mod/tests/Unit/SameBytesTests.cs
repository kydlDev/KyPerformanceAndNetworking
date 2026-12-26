// SameBytesTests.cs - unit tests: only blocks with the same content are the same (NET-32).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SameBytesTests
{
    [Test]
    public void SameContent()
    {
        Assert.That(SameBytes.Are(new byte[] { 1, 2, 3 }, new byte[] { 1, 2, 3 }), Is.True);
        Assert.That(SameBytes.Are(new byte[0], new byte[0]), Is.True);
    }

    [Test]
    public void OtherContent()
    {
        Assert.That(SameBytes.Are(new byte[] { 1, 2, 3 }, new byte[] { 1, 2, 4 }), Is.False);
        Assert.That(SameBytes.Are(new byte[] { 1, 2, 3 }, new byte[] { 1, 2 }), Is.False);
    }

    [Test]
    public void Missing_IsNeverTheSame()
    {
        Assert.That(SameBytes.Are(null, new byte[] { 1 }), Is.False);
        Assert.That(SameBytes.Are(new byte[] { 1 }, null), Is.False);
        Assert.That(SameBytes.Are(null, null), Is.False);
    }
}
