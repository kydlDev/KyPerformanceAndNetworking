// MistAroundPatch.cs - While the game makes mist around the player and the wisp lights, places are read once (REN-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>While the game makes mist around the player and the wisp lights, places are read once (REN-11).</summary>
[HarmonyPatch(typeof(ParticleMist), "Emit")]
internal static class MistAroundPatch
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
            ModLog.Warn($"MistAroundPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.Mist, ex);
        }

        if (RuleLog.Due("MistAroundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistAroundPatch", RuleLog.DetailSeconds, $"MistAroundPatch: open={MistPlaces.IsOpen}");
        }
    }

    // also when the game's method ends with an error
    internal static void Finalizer()
    {
        MistPlaces.Close();
        if (RuleLog.Due("MistAroundPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistAroundPatch.Finalizer", RuleLog.DetailSeconds, $"MistAroundPatch: " +
                                                                              $"open={MistPlaces.IsOpen}");
        }
    }
}
