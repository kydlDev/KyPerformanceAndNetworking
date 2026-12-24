// WalkingPickupPatch.cs - Marks the time in which the game collects items by itself (OWN-08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Marks the time in which the game collects items by itself (OWN-08).</summary>
[HarmonyPatch(typeof(Player), "AutoPickup")]
internal static class WalkingPickupPatch
{
    internal static void Prefix() => BagRoom.Walking = true;

    // also after an error, or no item could be picked up by hand any more
    internal static void Finalizer() => BagRoom.Walking = false;
}
