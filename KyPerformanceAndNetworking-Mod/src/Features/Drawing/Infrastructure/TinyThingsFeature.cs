// TinyThingsFeature.cs - What is only a point or two in the picture is not drawn (BIO-02). Off until its look is
// approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>What is only a point or two in the picture is not drawn (BIO-02). Off until its look is approved.</summary>
internal sealed class TinyThingsFeature : IFeature
{
    internal const string FeatureId = "tiny-things";
    private readonly FeatureGroup _group;

    internal TinyThingsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SkipTinyThings, DrawingFeature.TinyFar);
        ModLog.Verbose($"TinyThingsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("TinyThingsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("TinyThingsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("TinyThingsFeature.Stop", _group.Stop());
    }
}
