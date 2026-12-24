// MissingModsFeature.cs - Objects of a mod that is missing stay in the world (SAV-06).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>Objects of a mod that is missing stay in the world (SAV-06), with a switch of its own.</summary>
internal sealed class MissingModsFeature : IFeature
{
    internal const string FeatureId = "missing-mods";
    private readonly FeatureGroup _group;

    internal MissingModsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.KeepMissingMods, Kept);
        ModLog.Verbose($"MissingModsFeature: made, id={Id}");
    }

    /// <summary>SAV-06: what the server would delete is kept.</summary>
    internal static FeatureUnit Kept { get; } = FeatureUnits.Make("SAV-06", MissingMods.Forget,
        new SaveFormatPart(),
        new HarmonyPatchPart("SAV-06", typeof(MissingModsPatch), "objects of missing mods are deleted for good",
            "ZNetScene.CreateObjects"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MissingModsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MissingModsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MissingModsFeature.Stop", _group.Stop());
    }
}
