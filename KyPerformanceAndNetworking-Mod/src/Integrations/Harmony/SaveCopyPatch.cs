// SaveCopyPatch.cs - A save copies the values of the objects it writes, and only of those (SAV-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A save copies the values of the objects it writes, and only of those (SAV-01).</summary>
[HarmonyPatch(typeof(ZDOExtraData), "PrepareSave")]
internal static class SaveCopyPatch
{
    internal static bool Prefix()
    {
        bool run;
        try
        {
            run = !ModSettings.FeatureOn(ModSettings.FasterWorldSave) || !SaveCopy.TryRun();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SaveCopyPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(SavingFeature.Copying, ex);
            run = !LifecycleRules.IsAttached(SavingFeature.Copying.State);
        }

        if (RuleLog.Due("SaveCopyPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SaveCopyPatch", RuleLog.DetailSeconds, $"SaveCopyPatch: the game's method runs={run}");
        }

        return run;
    }
}
