// FarGroundFeature.cs - Ground that was dug or raised is seen from afar (REN-19). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>Ground that was dug or raised is seen from afar (REN-19). Off until it is proven.</summary>
internal sealed class FarGroundFeature : IFeature
{
    internal const string FeatureId = "far-ground";
    private readonly FeatureGroup _group;

    internal FarGroundFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FarChangedGround, Ground);
        ModLog.Verbose($"FarGroundFeature: made, id={Id}");
    }

    /// <summary>REN-19: has a switch of its own.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("REN-19", FarGround.Forget,
        new HarmonyPatchPart("REN-19", typeof(FarGroundPatch), "the far land does not know changed ground",
            "Heightmap.ApplyModifiers"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FarGroundFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FarGroundFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FarGroundFeature.Stop", _group.Stop());
    }
}
