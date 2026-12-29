// DistantPlayersFeature.cs - Very far players are only drawn, without an object (CRW-10). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>Very far players are only drawn, without an object (CRW-10). Off until it is proven.</summary>
internal sealed class DistantPlayersFeature : IFeature
{
    internal const string FeatureId = "distant-players";
    private readonly FeatureGroup _group;

    internal DistantPlayersFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.DistantPlayersDrawnOnly, Far);
        ModLog.Verbose($"DistantPlayersFeature: made, id={Id}");
    }

    /// <summary>CRW-10: has a switch of its own.</summary>
    internal static FeatureUnit Far { get; } = FeatureUnits.Make("CRW-10", DistantPlayers.Forget,
        new ListenerPart("DistantPlayers", () =>
        {
            DistantPlayers.Begin();
            FeatureBook.Listen(DistantPlayers.Round);
        }, () =>
        {
            FeatureBook.Quit(DistantPlayers.Round);
            DistantPlayers.End();
        }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("DistantPlayersFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("DistantPlayersFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("DistantPlayersFeature.Stop", _group.Stop());
    }
}
