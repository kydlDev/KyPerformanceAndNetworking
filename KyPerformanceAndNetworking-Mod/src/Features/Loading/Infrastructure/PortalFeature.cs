// PortalFeature.cs - The other side of a portal is prepared, with a switch of its own (STR-15). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>The other side of a portal is prepared, with a switch of its own (STR-15). Off by default.</summary>
internal sealed class PortalFeature : IFeature
{
    internal const string FeatureId = "portals";
    private readonly FeatureGroup _group;

    internal PortalFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.PreparePortals, Ahead);
        ModLog.Verbose($"PortalFeature: made, id={Id}");
    }

    /// <summary>STR-15: objects from the server, ground on the player's PC.</summary>
    internal static FeatureUnit Ahead { get; } = FeatureUnits.Make("STR-15", PortalAhead.Forget,
        new ListenerPart("PortalAhead", () =>
        {
            FeatureBook.Ticked += PortalAhead.Round;
            SendTurns.NextPlace = PortalAhead.GoalOf;
        }, () =>
        {
            FeatureBook.Ticked -= PortalAhead.Round;
            SendTurns.NextPlace = null;
        }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("PortalFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("PortalFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("PortalFeature.Stop", _group.Stop());
    }
}
