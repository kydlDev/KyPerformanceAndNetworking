// BrokenHealthPatch.cs - A health value that is not a number is never stored (FIX-05).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A health value that is not a number is never stored (FIX-05).</summary>
// kydl:read-only-observer - it replaces a broken number; the game itself decides what the creature does.
[HarmonyPatch(typeof(Character), nameof(Character.SetHealth))]
internal static class BrokenHealthPatch
{
    internal static void Prefix(Character __instance, ref float health)
    {
        if (float.IsNaN(health))
        {
            health = HealthRules.Usable(health, __instance.GetHealth(), __instance.GetMaxHealth(),
                __instance.IsPlayer());
            CreatureFixes.Health.Counter.Count(true);
            ModLog.Warn($"FIX-05: {__instance.name} got a health value that is not a number, stored {health:0.0}");
        }
    }
}
