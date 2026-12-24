// DrawingFeature.cs - Less work for the far picture (REN-01, 02, 07, 21). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Less work for the far picture (REN-01, 02, 07, 21). Off until its look is approved.</summary>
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

    /// <summary>REN-03: equal trees and rocks in one go; has a switch of its own.</summary>
    internal static FeatureUnit Equal { get; } = FeatureUnits.Make("REN-03", EqualThings.Forget);

    /// <summary>REN-07: shadows of small far things; has a switch of its own.</summary>
    internal static FeatureUnit Small { get; } = FeatureUnits.Make("REN-07", SmallShadows.Forget,
        new ListenerPart("SmallShadows", () => FeatureBook.Ticked += SmallShadows.Round,
            () => FeatureBook.Ticked -= SmallShadows.Round));

    /// <summary>FND-10: keeps a frame rate; has a switch of its own.</summary>
    internal static FeatureUnit Keeping { get; } = FeatureUnits.Make("FND-10", QualitySteps.Forget,
        new ListenerPart("QualitySteps", () => FeatureBook.Ticked += QualitySteps.Round,
            () => FeatureBook.Ticked -= QualitySteps.Round));
}
