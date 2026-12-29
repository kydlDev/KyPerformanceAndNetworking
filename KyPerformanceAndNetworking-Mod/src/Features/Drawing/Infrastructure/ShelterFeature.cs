// ShelterFeature.cs - The picture from above for rain and snow is renewed only when needed (REN-38). Off until proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The picture from above for rain and snow is renewed only when needed (REN-38). Off until proven.</summary>
internal sealed class ShelterFeature : IFeature
{
    internal const string FeatureId = "rain-shelter";
    private readonly FeatureGroup _group;

    internal ShelterFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.ShelterWhenNeeded, Picture);
        ModLog.Verbose($"ShelterFeature: made, id={Id}");
    }

    /// <summary>REN-38: once a second becomes only after a change.</summary>
    internal static FeatureUnit Picture { get; } = FeatureUnits.Make("REN-38", ShelterPicturePatch.Forget,
        new HarmonyPatchPart("REN-38", typeof(ShelterPicturePatch), "everything is drawn from above once a second",
            "DepthCamera.RenderDepth"),
        new ListenerPart("PiecesGone", () => Changes.PieceGone += ShelterPicturePatch.PieceGone,
            () => Changes.PieceGone -= ShelterPicturePatch.PieceGone));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("ShelterFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("ShelterFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("ShelterFeature.Stop", _group.Stop());
    }
}
