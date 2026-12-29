// GroundFollowFeature.cs - Figures of others follow the ground between two messages (MOT-05). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Motion.Infrastructure;

/// <summary>Figures of others follow the ground between two messages (MOT-05). Off by default.</summary>
internal sealed class GroundFollowFeature : IFeature
{
    internal const string FeatureId = "ground-follow";
    private readonly FeatureGroup _group;

    internal GroundFollowFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FollowGround, Hills);
        ModLog.Verbose($"GroundFollowFeature: made, id={Id}");
    }

    /// <summary>MOT-05: has a switch of its own.</summary>
    internal static FeatureUnit Hills { get; } = FeatureUnits.Make("MOT-05", () => { },
        new ListenerPart("GroundFollow", () => GroundFollow.Switch(true), () => GroundFollow.Switch(false)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("GroundFollowFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("GroundFollowFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("GroundFollowFeature.Stop", _group.Stop());
    }
}
