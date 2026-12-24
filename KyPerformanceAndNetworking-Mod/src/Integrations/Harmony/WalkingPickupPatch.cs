// WalkingPickupPatch.cs - Marks the time in which the game collects items by itself (OWN-08b).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Marks the time in which the game collects items by itself (OWN-08b).</summary>
[HarmonyPatch(typeof(Player), "AutoPickup")]
internal static class WalkingPickupPatch
{
    internal static void Prefix()
    {
        BagRoom.Walking = true;

        if (RuleLog.Due("WalkingPickupPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WalkingPickupPatch.Prefix", RuleLog.DetailSeconds, $"WalkingPickupPatch.Prefix: " +
                                                                              $"walking={BagRoom.Walking}");
        }
    }

    // also after an error, or no item could be picked up by hand any more
    internal static void Finalizer()
    {
        BagRoom.Walking = false;

        if (RuleLog.Due("WalkingPickupPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WalkingPickupPatch.Finalizer", RuleLog.DetailSeconds, $"WalkingPickupPatch.Finalizer: " +
                $"walking={BagRoom.Walking}");
        }
    }
}
