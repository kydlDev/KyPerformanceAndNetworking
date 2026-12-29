// FarChangesFeature.cs - Changes of far buildings go together (NET-25). An experiment, off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Changes of far buildings go together (NET-25). An experiment, off by default.</summary>
internal sealed class FarChangesFeature : IFeature
{
    internal const string FeatureId = "far-changes";
    private readonly FeatureGroup _group;

    internal FarChangesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FarBuildings, Changes);
        ModLog.Verbose($"FarChangesFeature: made, id={Id}");
    }

    /// <summary>NET-25: what may wait a moment; works inside the patch of NET-06.</summary>
    internal static FeatureUnit Changes { get; } = FeatureUnits.Make("NET-25", FarChanges.Forget,
        new ListenerPart("FarChanges", () => SendList.Collected += FarChanges.Hold,
            () => SendList.Collected -= FarChanges.Hold));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FarChangesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FarChangesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FarChangesFeature.Stop", _group.Stop());
    }
}
