// ItemOnFloorPatch.cs - An item on a floor below the ground stays there (FIX-01).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>An item on a floor below the ground stays there (FIX-01).</summary>
[HarmonyPatch(typeof(ItemDrop), "TerrainCheck")]
internal static class ItemOnFloorPatch
{
    // the game lifts by its own rule from here on; ours is only asked for a thing that would be lifted
    private const float LiftedBelow = 0.5f;

    internal static bool Prefix(ItemDrop __instance)
    {
        bool lift = !FloorBelow.Holds(__instance.transform, LiftedBelow);
        if (RuleLog.Due("ItemOnFloorPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ItemOnFloorPatch", RuleLog.DetailSeconds, $"ItemOnFloorPatch: {__instance.name}, returns " +
                                                                     $"{lift}");
        }

        return lift;
    }
}
