// LoadingFeature.cs - Creates objects as fast as the PC allows (STR-02).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Creates objects as fast as the PC allows (STR-02).</summary>
internal sealed class LoadingFeature : IFeature
{
    internal const string FeatureId = "loading";
    private readonly FeatureGroup _group;

    internal LoadingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.EnableLoading, Creation);
        ModLog.Verbose($"LoadingFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>STR-02, first part: a time limit instead of a fixed number of objects.</summary>
    internal static FeatureUnit Creation { get; } = FeatureUnits.Make("STR-02", CreationPacePatch.Forget,
        new HarmonyPatchPart("STR-02", typeof(CreationPacePatch), "objects appear at the game's pace",
            "ZNetScene.CreateObjectsSorted"));
}
