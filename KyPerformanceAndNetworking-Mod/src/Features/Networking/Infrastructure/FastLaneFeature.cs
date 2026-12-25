// FastLaneFeature.cs - Places of moving things on a fast lane of their own (NET-12). Off until it was tried with two
// PCs.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Places of moving things on a fast lane of their own (NET-12). Off until it was tried with two PCs. It rests
///     while the even movement of others is on, which reads its places from the normal records.
/// </summary>
internal sealed class FastLaneFeature : IFeature
{
    internal const string FeatureId = "fast-lane";
    private readonly FeatureGroup _group;

    internal FastLaneFeature()
    {
        Talk.Offer(FastLane.Ability, () => LifecycleRules.IsAttached(NetworkingFeature.Fast.State) &&
                                           !LifecycleRules.IsAttached(MotionFeature.Figures.State), FastLane.Take);
        _group = new FeatureGroup(FeatureId, () => ModSettings.FastLane, NetworkingFeature.Fast);
        ModLog.Verbose($"FastLaneFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FastLaneFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FastLaneFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FastLaneFeature.Stop", _group.Stop());
    }
}
