// LeanPacketsFeature.cs - Packets go to Steam and back without copies in between (NET-11). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Packets go to Steam and back without copies in between (NET-11). Off by default.</summary>
internal sealed class LeanPacketsFeature : IFeature
{
    internal const string FeatureId = "lean-packets";
    private readonly FeatureGroup _group;

    internal LeanPacketsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LeanPackets, SteamPost.Packets);
        ModLog.Verbose($"LeanPacketsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("LeanPacketsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("LeanPacketsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("LeanPacketsFeature.Stop", _group.Stop());
    }
}
