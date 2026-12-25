// FarFiguresFeature.cs - Far figures of a crowd are animated less often (CRW-02). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>Far figures of a crowd are animated less often (CRW-02). Off until its look is approved.</summary>
internal sealed class FarFiguresFeature : IFeature
{
    internal const string FeatureId = "far-figures";
    private readonly FeatureGroup _group;

    internal FarFiguresFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.CalmFarFigures, FiguresFeature.Far);
        ModLog.Verbose($"FarFiguresFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FarFiguresFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FarFiguresFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FarFiguresFeature.Stop", _group.Stop());
    }
}
