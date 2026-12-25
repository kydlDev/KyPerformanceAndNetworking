// MistFeature.cs - Mist looks the same at every frame rate (FIX-28). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Mist looks the same at every frame rate (FIX-28). Off until its look is approved.</summary>
internal sealed class MistFeature : IFeature
{
    internal const string FeatureId = "mist";
    private readonly FeatureGroup _group;

    internal MistFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.EvenMist, DrawingFeature.Mist);
        ModLog.Verbose($"MistFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MistFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MistFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MistFeature.Stop", _group.Stop());
    }
}
