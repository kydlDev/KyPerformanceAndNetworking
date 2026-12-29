// TailPatch.cs - Serpents and other long bodies move the same at any frame rate (FIX-26).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Serpents and other long bodies move the same at any frame rate (FIX-26).</summary>
[HarmonyPatch(typeof(Tail), nameof(Tail.CustomLateUpdate))]
internal static class TailPatch
{
    internal static void Prefix(ref float ___m_smoothness, float dt, out float __state)
    {
        __state = ___m_smoothness;
        ___m_smoothness = TailRules.PartOfWay(__state, dt);
        CreatureFixes.Tails.Counter.Count(!Exactly.Same(__state, ___m_smoothness));
        if (RuleLog.Due("TailPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TailPatch", RuleLog.DetailSeconds, $"TailPatch: {__state:0.000} -> {___m_smoothness:0.000}");
        }
    }

    // also after an error in the game's method: the value belongs to the creature
    internal static void Finalizer(ref float ___m_smoothness, float __state)
    {
        ___m_smoothness = __state;

        if (RuleLog.Due("TailPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TailPatch.Finalizer", RuleLog.DetailSeconds, $"TailPatch.Finalizer: smoothness " +
                                                                        $"{__state:0.000}");
        }
    }
}
