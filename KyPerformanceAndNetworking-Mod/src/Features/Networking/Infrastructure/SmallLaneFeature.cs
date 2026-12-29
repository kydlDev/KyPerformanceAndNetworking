// SmallLaneFeature.cs - Small messages go before all others (NET-13). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Small messages go before all others (NET-13). Off by default.</summary>
internal sealed class SmallLaneFeature : IFeature
{
    internal const string FeatureId = "small-lane";
    private readonly FeatureGroup _group;

    internal SmallLaneFeature()
    {
        foreach (string ability in new[] { PcReports.Ability, HuntReports.Ability, ServerWord.Ability })
        {
            SteamPost.Alone.Add(ability.GetStableHashCode());
        }

        _group = new FeatureGroup(FeatureId, () => ModSettings.SmallMessagesFirst, SteamPost.SmallLane);
        ModLog.Verbose($"SmallLaneFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SmallLaneFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SmallLaneFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SmallLaneFeature.Stop", _group.Stop());
    }
}
