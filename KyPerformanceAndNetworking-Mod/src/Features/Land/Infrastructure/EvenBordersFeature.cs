// EvenBordersFeature.cs - A tool at a tile border paints each point once (FIX-31). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Land.Infrastructure;

/// <summary>A tool at a tile border paints each point once (FIX-31). Off by default.</summary>
internal sealed class EvenBordersFeature : IFeature
{
    internal const string FeatureId = "even-borders";
    private readonly FeatureGroup _group;

    internal EvenBordersFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.EvenTileBorders, Borders);
        ModLog.Verbose($"EvenBordersFeature: made, id={Id}");
    }

    /// <summary>FIX-31: has a switch of its own.</summary>
    internal static FeatureUnit Borders { get; } = FeatureUnits.Make("FIX-31", () => { },
        new HarmonyPatchPart("FIX-31", typeof(TileBorderPatch), "points at a tile border are painted twice",
            "TerrainComp.TryGetNeighbor"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("EvenBordersFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("EvenBordersFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("EvenBordersFeature.Stop", _group.Stop());
    }
}
