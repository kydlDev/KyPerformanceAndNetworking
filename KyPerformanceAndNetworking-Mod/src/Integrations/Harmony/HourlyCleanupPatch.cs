// HourlyCleanupPatch.cs - The hourly cleanup waits for a moment when nobody notices it (SAV-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The hourly cleanup waits for a moment when nobody notices it (SAV-11).</summary>
[HarmonyPatch(typeof(Game), nameof(Game.CollectResourcesCheckPeriodic))]
internal static class HourlyCleanupPatch
{
    internal static bool Prefix()
    {
        bool run = false;
        try
        {
            UnusedThings.Wait();
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"HourlyCleanupPatch: the game does it now - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MemoryFeature.Unloading, ex);
        }

        ModLog.Verbose($"HourlyCleanupPatch: returns {run}");
        return run;
    }
}
