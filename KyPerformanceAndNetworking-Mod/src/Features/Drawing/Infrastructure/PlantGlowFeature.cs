// PlantGlowFeature.cs - Glowing plants light up the ground only near the player (REN-08). Off until approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Glowing plants light up the ground only near the player (REN-08). Off until approved.</summary>
internal sealed class PlantGlowFeature : IFeature
{
    internal const string FeatureId = "plant-glow";
    private readonly FeatureGroup _group;

    internal PlantGlowFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FarPlantsGiveNoLight, DrawingFeature.PlantGlow);
        ModLog.Verbose($"PlantGlowFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("PlantGlowFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("PlantGlowFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("PlantGlowFeature.Stop", _group.Stop());
    }
}
