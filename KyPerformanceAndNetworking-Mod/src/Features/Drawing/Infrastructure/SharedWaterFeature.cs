// SharedWaterFeature.cs - Tiles of water that look the same share one material (REN-25). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Tiles of water that look the same share one material (REN-25). Off until it is proven.</summary>
internal sealed class SharedWaterFeature : IFeature
{
    internal const string FeatureId = "shared-water";
    private readonly FeatureGroup _group;

    internal SharedWaterFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.ShareWaterMaterial, Shared);
        ModLog.Verbose($"SharedWaterFeature: made, id={Id}");
    }

    /// <summary>REN-25: has a switch of its own.</summary>
    internal static FeatureUnit Shared { get; } = FeatureUnits.Make("REN-25", SharedWater.Forget,
        new ListenerPart("SharedWater", () => FeatureBook.Listen(SharedWater.Round),
            () => FeatureBook.Quit(SharedWater.Round)),
        new HarmonyPatchPart("REN-25", typeof(WaterTimePatch), "every tile of water has a material of its own",
            "WaterVolume.UpdateMaterials"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SharedWaterFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SharedWaterFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SharedWaterFeature.Stop", _group.Stop());
    }
}
