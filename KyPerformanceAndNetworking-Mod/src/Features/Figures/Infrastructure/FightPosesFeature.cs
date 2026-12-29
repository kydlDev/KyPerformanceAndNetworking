// FightPosesFeature.cs - Far fights are drawn from ready poses (CRW-03b). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>Far fights are drawn from ready poses (CRW-03b). Off until it is proven.</summary>
internal sealed class FightPosesFeature : IFeature
{
    internal const string FeatureId = "fight-poses";
    private readonly FeatureGroup _group;

    internal FightPosesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FarFightsFromPoses, Fights);
        ModLog.Verbose($"FightPosesFeature: made, id={Id}");
    }

    /// <summary>CRW-03b: has a switch of its own.</summary>
    internal static FeatureUnit Fights { get; } = FeatureUnits.Make("CRW-03b", () => { },
        new ListenerPart("FightPoses", () => FightPoses.Switch(true), () => FightPoses.Switch(false)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FightPosesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FightPosesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FightPosesFeature.Stop", _group.Stop());
    }
}
