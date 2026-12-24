// AutosavePatch.cs - The automatic save of a host waits for a calm moment (SAV-05).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The automatic save of a host waits for a calm moment (SAV-05).</summary>
[HarmonyPatch(typeof(Game), "UpdateSaving")]
internal static class AutosavePatch
{
    internal static bool Prefix(Game __instance, float dt)
    {
        bool run = true;
        try
        {
            run = !AutosaveMoment.Waits(__instance, dt);
            QuietSaveFeature.Moment.Counter.Count(run);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"AutosavePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(QuietSaveFeature.Moment, ex);
        }

        if (RuleLog.Due("AutosavePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AutosavePatch", RuleLog.DetailSeconds, $"AutosavePatch: returns {run}");
        }

        return run;
    }
}
