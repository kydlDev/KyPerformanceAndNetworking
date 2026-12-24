// FeastPortionsPatch.cs - A feast shows what is left after somebody else ate from it (FIX-20).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A feast shows what is left after somebody else ate from it (FIX-20). The message "somebody ate" arrives before
///     the new number does, so the game draws the old one. It is drawn again a moment later.
/// </summary>
[HarmonyPatch(typeof(Feast), nameof(Feast.RPC_OnEat))]
internal static class FeastPortionsPatch
{
    private const float SoonSeconds = 1f;
    private const float LateSeconds = 4f;

    internal static void Postfix(Feast __instance)
    {
        __instance.Invoke(nameof(Feast.UpdateVisual), SoonSeconds);
        __instance.Invoke(nameof(Feast.UpdateVisual), LateSeconds);
        FixesFeature.Feasts.Counter.Count(true);
        ModLog.Verbose($"FeastPortionsPatch: {__instance.name} is drawn again after {SoonSeconds:0}s and " +
                       $"{LateSeconds:0}s");
    }
}
