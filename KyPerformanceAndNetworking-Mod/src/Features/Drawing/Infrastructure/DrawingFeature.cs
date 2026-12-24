// DrawingFeature.cs - Far buildings are drawn as blocks (REN-01, REN-02, REN-21). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Far buildings are drawn as blocks (REN-01, REN-02, REN-21). Off until its look is approved.</summary>
internal sealed class DrawingFeature : IFeature
{
    internal const string FeatureId = "drawing";
    private readonly FeatureGroup _group;

    internal DrawingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FarBuildingsAsBlocks, Far);
        ModLog.Verbose($"DrawingFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>REN-02: blocks of far buildings.</summary>
    internal static FeatureUnit Far { get; } = FeatureUnits.Make("REN-02", FarBuildings.Forget,
        new ListenerPart("FarBuildings", () => FeatureBook.Ticked += FarBuildings.Round,
            () => FeatureBook.Ticked -= FarBuildings.Round),
        new HarmonyPatchPart("REN-02", typeof(PieceGonePatch), "buildings are drawn piece by piece",
            "WearNTear.OnDestroy"));
}
