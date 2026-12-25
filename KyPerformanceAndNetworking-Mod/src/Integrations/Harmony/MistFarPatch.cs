// MistFarPatch.cs - While the game makes mist at the far sources, places are read once (REN-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>While the game makes mist at the far sources, places are read once (REN-11).</summary>
[HarmonyPatch(typeof(ParticleMist), "MisterEmit")]
internal static class MistFarPatch
{
    internal static void Prefix()
    {
        try
        {
            MistPlaces.Open();
        }
        catch (Exception ex)
        {
            MistPlaces.Close();
            ModLog.Warn($"MistFarPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.Mist, ex);
        }

        if (RuleLog.Due("MistFarPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistFarPatch", RuleLog.DetailSeconds, $"MistFarPatch: open={MistPlaces.IsOpen}");
        }
    }

    // also when the game's method ends with an error
    internal static void Finalizer()
    {
        MistPlaces.Close();
        if (RuleLog.Due("MistFarPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistFarPatch.Finalizer", RuleLog.DetailSeconds, $"MistFarPatch: open={MistPlaces.IsOpen}");
        }
    }
}
