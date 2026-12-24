// UntameableBreedingPatch.cs - A creature that breeds but cannot be tamed no longer writes errors (FIX-07).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A creature that breeds but cannot be tamed no longer writes errors (FIX-07). The game asks its missing tame part
///     every half minute; without one it can never breed, so nothing is lost.
/// </summary>
// kydl:read-only-observer - it only leaves out a call that ends in an error; the creature is not touched.
[HarmonyPatch(typeof(Procreation), "Procreate")]
internal static class UntameableBreedingPatch
{
    internal static bool Prefix(Procreation __instance, Tameable ___m_tameable)
    {
        bool run = ___m_tameable != null;
        FixesFeature.Breeding.Counter.Count(!run);
        if (RuleLog.Due("UntameableBreedingPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UntameableBreedingPatch", RuleLog.DetailSeconds,
                $"UntameableBreedingPatch: {__instance.name}, the game's method runs={run}");
        }

        return run;
    }
}
