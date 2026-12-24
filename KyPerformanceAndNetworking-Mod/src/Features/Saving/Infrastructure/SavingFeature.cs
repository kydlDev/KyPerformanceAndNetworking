// SavingFeature.cs - Nothing another player changed is missing from the world's save (SAV-03).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>Nothing another player changed is missing from the world's save (SAV-03).</summary>
internal sealed class SavingFeature : IFeature
{
    internal const string FeatureId = "saving";
    private readonly FeatureGroup _group;

    internal SavingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SaveOthersChanges, Received);
        ModLog.Verbose($"SavingFeature: made, id={Id}");
    }

    /// <summary>SAV-03: a record that came from another player marks its area for the next save.</summary>
    internal static FeatureUnit Received { get; } = FeatureUnits.Make("SAV-03", () => { },
        new ListenerPart("ReceivedRecords", () => Changes.Received += ReceivedRecords.Mark,
            () => Changes.Received -= ReceivedRecords.Mark));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SavingFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SavingFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SavingFeature.Stop", _group.Stop());
    }
}
