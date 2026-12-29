// DrawingFeature.cs - Less work for the far picture (REN-01, 02, 07, 21).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Less work for the far picture (REN-01, 02, 07, 21).</summary>
internal sealed class DrawingFeature : IFeature
{
    internal const string FeatureId = "drawing";
    private readonly FeatureGroup _group;

    internal DrawingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FarBuildingsAsBlocks, SceneryUnits.Guard,
            SceneryUnits.Far,
            SceneryUnits.FarMeshes);
        ModLog.Verbose($"DrawingFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("DrawingFeature.IsEnabled", _group.IsEnabled() && CrashGuard.Allows());
    }

    public bool Start()
    {
        return RuleLog.Decision("DrawingFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("DrawingFeature.Stop", _group.Stop());
    }
}
