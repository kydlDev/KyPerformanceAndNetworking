// SaveCopyFeature.cs - A world save copies only what it writes (SAV-01). Off by default; then its patch is not
// attached.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>A world save copies only what it writes (SAV-01). Off by default; then its patch is not attached.</summary>
internal sealed class SaveCopyFeature : IFeature
{
    internal const string FeatureId = "save-copy";
    private readonly FeatureGroup _group;

    internal SaveCopyFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.ShorterSaveFreeze, Copying);
        ModLog.Verbose($"SaveCopyFeature: made, id={Id}");
    }

    /// <summary>SAV-01: the copy a save is written from.</summary>
    internal static FeatureUnit Copying { get; } = FeatureUnits.Make("SAV-01", () => { },
        new SaveFormatPart(),
        new HarmonyPatchPart("SAV-01", typeof(SaveCopyPatch), "a save copies the whole world",
            "ZDOExtraData.PrepareSave"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SaveCopyFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SaveCopyFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SaveCopyFeature.Stop", _group.Stop());
    }
}
