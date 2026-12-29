// WaterTimePatch.cs - The time of the waves is set once for all tiles that share a material (REN-25).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The time of the waves is set once for all tiles that share a material (REN-25).</summary>
[HarmonyPatch(typeof(WaterVolume), nameof(WaterVolume.UpdateMaterials))]
internal static class WaterTimePatch
{
    // the game's own way would make a new copy for the tile
    internal static bool Prefix(WaterVolume __instance)
    {
        bool ours = SharedWater.Moves(__instance);
        SharedWaterFeature.Shared.Counter.Count(ours);
        return RuleLog.Decision("WaterTimePatch", !ours);
    }
}
