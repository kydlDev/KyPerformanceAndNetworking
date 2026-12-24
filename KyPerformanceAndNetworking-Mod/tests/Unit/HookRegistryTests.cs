// HookRegistryTests.cs - unit tests of the list of owned game methods (FND-03).

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HookRegistryTests
{
    private const string Sending = "NET-01", Window = "NET-03";
    private const string SendPeers = "ZDOMan.SendZDOToPeers2", SendZdos = "ZDOMan.SendZDOs";

    [Test]
    public void Claim_FreeMethodsGetTheFeatureAsOwner()
    {
        var hooks = new HookRegistry();
        Assert.That(hooks.Claim(Sending, new[] { SendPeers, SendZdos }), Is.Empty);
        Assert.That(hooks.OwnerOf(SendPeers), Is.EqualTo(Sending));
        Assert.That(hooks.OwnerOf(SendZdos), Is.EqualTo(Sending));
        Assert.That(hooks.Count, Is.EqualTo(2));
    }

    [Test]
    public void Claim_AMethodWithAnOwnerClaimsNothingAndNamesTheOwner()
    {
        var hooks = new HookRegistry();
        hooks.Claim(Sending, new[] { SendPeers });
        Assert.That(hooks.Claim(Window, new[] { SendZdos, SendPeers }),
            Is.EqualTo(new[] { $"{SendPeers} belongs to {Sending}" }));
        Assert.That(hooks.OwnerOf(SendPeers), Is.EqualTo(Sending));
        Assert.That(hooks.OwnerOf(SendZdos), Is.Null);
    }

    [Test]
    public void Claim_TheSameFeatureMayAskAgain()
    {
        var hooks = new HookRegistry();
        hooks.Claim(Sending, new[] { SendPeers });
        Assert.That(hooks.Claim(Sending, new[] { SendPeers }), Is.Empty);
        Assert.That(hooks.Count, Is.EqualTo(1));
    }

    [Test]
    public void Release_GivesBackOnlyTheFeaturesOwnMethods()
    {
        var hooks = new HookRegistry();
        hooks.Claim(Sending, new[] { SendPeers });
        hooks.Claim(Window, new[] { SendZdos });
        Assert.That(hooks.Release(Sending), Is.EqualTo(1));
        Assert.That(hooks.OwnerOf(SendPeers), Is.Null);
        Assert.That(hooks.OwnerOf(SendZdos), Is.EqualTo(Window));
        Assert.That(hooks.Release(Sending), Is.Zero);
    }
}
