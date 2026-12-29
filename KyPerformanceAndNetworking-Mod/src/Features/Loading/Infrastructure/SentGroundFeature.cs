// SentGroundFeature.cs - A server sends the ground ahead of a traveller (STR-13). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>A server sends the ground ahead of a traveller (STR-13). Off by default.</summary>
internal sealed class SentGroundFeature : IFeature
{
    internal const string FeatureId = "sent-ground";
    private readonly FeatureGroup _group;

    internal SentGroundFeature()
    {
        Talk.Offer(SentGround.Ability, () => LifecycleRules.IsAttached(Ground.State), SentGround.Take);
        _group = new FeatureGroup(FeatureId, () => ModSettings.GroundFromServer, Ground);
        ModLog.Verbose($"SentGroundFeature: made, id={Id}");
    }

    /// <summary>STR-13: has a switch of its own.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("STR-13", SentGround.Forget,
        new ListenerPart("SentGround", () => FeatureBook.Listen(SentGround.Round),
            () => FeatureBook.Quit(SentGround.Round)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SentGroundFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SentGroundFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SentGroundFeature.Stop", _group.Stop());
    }
}
