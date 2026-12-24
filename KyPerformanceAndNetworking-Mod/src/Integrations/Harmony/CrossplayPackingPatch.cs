// CrossplayPackingPatch.cs - A crossplay connection packs its messages without stopping the game (NET-15).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A crossplay connection packs its messages without stopping the game (NET-15). Runs on the game's packing thread,
///     which holds its lock here.
/// </summary>
[HarmonyPatch(typeof(PlayFabZLibWorkQueue), "Execute")]
internal static class CrossplayPackingPatch
{
    internal static bool Prefix(PlayFabZLibWorkQueue __instance)
    {
        bool run = true;
        try
        {
            run = !CrossplayPacking.TryTake(__instance);
        }
        catch (Exception ex)
        {
            // a feature may only be switched off on the main thread; the game's own way goes on
            run = true;
            ModLog.Warn($"CrossplayPackingPatch: {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.Due("CrossplayPackingPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrossplayPackingPatch", RuleLog.DetailSeconds, $"CrossplayPackingPatch: returns {run}");
        }

        return run;
    }
}
