// ForeignStepsFeature.cs - One broken mod does not stop the world (FND-15). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

/// <summary>One broken mod does not stop the world (FND-15), with a switch of its own.</summary>
internal sealed class ForeignStepsFeature : IFeature
{
    internal const string FeatureId = "foreign-steps";
    private readonly FeatureGroup _group;

    internal ForeignStepsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.GoOnAfterModErrors, GameStartFeature.Foreign);
        ModLog.Verbose($"ForeignStepsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("ForeignStepsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("ForeignStepsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("ForeignStepsFeature.Stop", _group.Stop());
    }
}
