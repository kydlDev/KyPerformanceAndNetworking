// SavingFeature.cs - Nothing another player changed is missing from the world's save (SAV-03).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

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

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>SAV-03: a record that came from another player marks its area for the next save.</summary>
    internal static FeatureUnit Received { get; } = FeatureUnits.Make("SAV-03", () => { },
        new HarmonyPatchPart("SAV-03", typeof(ReceivedRecordPatch), "changes of other players can miss a save",
            "ZDO.Deserialize"));
}
