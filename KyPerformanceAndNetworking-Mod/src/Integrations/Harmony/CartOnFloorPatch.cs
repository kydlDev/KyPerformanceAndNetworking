// CartOnFloorPatch.cs - A cart or anything else that floats, on a floor below the ground, stays there (FIX-01).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A cart or anything else that floats, on a floor below the ground, stays there (FIX-01).</summary>
[HarmonyPatch(typeof(Floating), "TerrainCheck")]
internal static class CartOnFloorPatch
{
    // the game lifts by its own rule from here on; ours is only asked for a thing that would be lifted
    private const float LiftedBelow = 0.5f;

    internal static bool Prefix(Floating __instance)
    {
        bool lift = !FloorBelow.Holds(__instance.transform, LiftedBelow);
        if (RuleLog.Due("CartOnFloorPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CartOnFloorPatch", RuleLog.DetailSeconds, $"CartOnFloorPatch: {__instance.name}, returns " +
                                                                     $"{lift}");
        }

        return lift;
    }
}
