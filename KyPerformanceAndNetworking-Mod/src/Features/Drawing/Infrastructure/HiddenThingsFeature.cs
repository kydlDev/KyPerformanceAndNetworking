// HiddenThingsFeature.cs - Furniture, lamps and flames behind walls are not drawn (REN-05).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Furniture, lamps and flames behind walls are not drawn (REN-05).</summary>
internal sealed class HiddenThingsFeature : IFeature
{
    internal const string FeatureId = "hidden-things";
    private readonly FeatureGroup _group;

    internal HiddenThingsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.SkipHiddenThings, DrawingFeature.BehindWalls);
        ModLog.Verbose($"HiddenThingsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("HiddenThingsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("HiddenThingsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("HiddenThingsFeature.Stop", _group.Stop());
    }
}
