// WaveTurnsPatch.cs - Waves are calculated once per physics step, not once per picture (SIM-15).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Movement.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Waves are calculated once per physics step, not once per picture (SIM-15).</summary>
[HarmonyPatch(typeof(WaterVolume), nameof(WaterVolume.UpdateFloaters))]
internal static class WaveTurnsPatch
{
    internal static bool Prefix()
    {
        bool run = true;
        try
        {
            run = WaveTurns.IsNeeded();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"WaveTurnsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Waves, ex);
        }

        if (RuleLog.Due("WaveTurnsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaveTurnsPatch", RuleLog.DetailSeconds, $"WaveTurnsPatch: returns {run}");
        }

        return run;
    }
}
