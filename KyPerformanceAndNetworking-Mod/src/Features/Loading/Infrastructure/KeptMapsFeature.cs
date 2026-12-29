// KeptMapsFeature.cs - The picture of a world map stays on the disk (C09). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>The picture of a world map stays on the disk (C09). Off by default.</summary>
internal sealed class KeptMapsFeature : IFeature
{
    internal const string FeatureId = "kept-maps";
    private readonly FeatureGroup _group;

    internal KeptMapsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.KeepWorldMaps, Maps);
        ModLog.Verbose($"KeptMapsFeature: made, id={Id}");
    }

    /// <summary>C09: has a switch of its own; works inside of STR-20.</summary>
    internal static FeatureUnit Maps { get; } = FeatureUnits.Make("C09-map", () => { },
        new ListenerPart("KeptMaps", KeptMaps.Begin, KeptMaps.End));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("KeptMapsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("KeptMapsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("KeptMapsFeature.Stop", _group.Stop());
    }
}
