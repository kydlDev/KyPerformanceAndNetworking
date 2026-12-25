// SharedFlamesFeature.cs - Far flames of one kind show the picture of a few that run (REN-14).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Far flames of one kind show the picture of a few that run (REN-14).</summary>
internal sealed class SharedFlamesFeature : IFeature
{
    internal const string FeatureId = "shared-flames";
    private readonly FeatureGroup _group;

    internal SharedFlamesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.ShareFarFlames, DrawingFeature.FlamesShared);
        ModLog.Verbose($"SharedFlamesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SharedFlamesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SharedFlamesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SharedFlamesFeature.Stop", _group.Stop());
    }
}
