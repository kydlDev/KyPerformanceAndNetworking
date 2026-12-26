// KnownServersTests.cs - unit tests: a server that changed can always be joined again (NET-34).

using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class KnownServersTests
{
    private KnownServers _servers;

    [SetUp]
    public void SetUp()
    {
        _servers = new KnownServers();
    }

    [Test]
    public void AfterOneJoin_TheQuestionIsLeftOut()
    {
        Assert.That(_servers.MaySkip("a"), Is.False);
        Assert.That(_servers.Joined("a"), Is.True);
        Assert.That(_servers.MaySkip("a"), Is.True);
        Assert.That(_servers.Joined("a"), Is.False, "nothing new to write");
        Assert.That(_servers.MaySkip("a"), Is.True);
    }

    [Test]
    public void WhenTheJoinDidNotWork_TheNextOneAsks()
    {
        _servers.Joined("a");
        _servers.MaySkip("a");
        Assert.That(_servers.MaySkip("a"), Is.False);
        Assert.That(_servers.All, Is.Empty);
    }

    [Test]
    public void OnlyTheLastOnes_AreKept_TheNewestFirst()
    {
        foreach (int i in Enumerable.Range(0, KnownServers.Most + 5))
        {
            _servers.Joined($"{i}");
        }

        Assert.That(_servers.All, Has.Count.EqualTo(KnownServers.Most));
        Assert.That(_servers.All[0], Is.EqualTo($"{KnownServers.Most + 4}"));
    }

    [Test]
    public void AFileWithNonsense_IsReadAsFarAsItGoes()
    {
        _servers.Load(new[] { "a", "", "a", "  ", "b" });
        Assert.That(_servers.All, Is.EqualTo(new[] { "a", "b" }));
    }
}
