// EqualThingsFeature.cs - Equal trees, rocks and bushes are drawn in one go (REN-03).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Equal trees, rocks and bushes are drawn in one go (REN-03).</summary>
internal sealed class EqualThingsFeature : IFeature
{
    internal const string FeatureId = "equal-things";
    private readonly FeatureGroup _group;

    internal EqualThingsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.EqualThingsTogether, SceneryUnits.Equal);
        SceneryUnits.Equal.EnterWorld = EqualThings.Allow;
        ModLog.Verbose($"EqualThingsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("EqualThingsFeature.IsEnabled", _group.IsEnabled() && CrashGuard.Allows());
    }

    public bool Start()
    {
        return RuleLog.Decision("EqualThingsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("EqualThingsFeature.Stop", _group.Stop());
    }
}
