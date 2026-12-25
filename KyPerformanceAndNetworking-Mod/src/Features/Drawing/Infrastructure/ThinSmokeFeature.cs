// ThinSmokeFeature.cs - Only a share of the smoke is drawn (REN-26).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Only a share of the smoke is drawn (REN-26).</summary>
internal sealed class ThinSmokeFeature : IFeature
{
    internal const string FeatureId = "thin-smoke";
    private readonly FeatureGroup _group;

    internal ThinSmokeFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.ThinSmoke, DrawingFeature.ThinSmoke);
        ModLog.Verbose($"ThinSmokeFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("ThinSmokeFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("ThinSmokeFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("ThinSmokeFeature.Stop", _group.Stop());
    }
}
