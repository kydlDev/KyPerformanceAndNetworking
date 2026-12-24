// EquipmentPatch.cs - Worn gear is only read again after the data of its wearer changed (SIM-22).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Worn gear is only read again after the data of its wearer changed (SIM-22).</summary>
[HarmonyPatch(typeof(VisEquipment), "UpdateVisuals")]
internal static class EquipmentPatch
{
    private const double FullSeconds = 1d, SettleSeconds = 0d;
    private static readonly RefreshMemory Memory = new(FullSeconds, SettleSeconds);

    internal static void Forget()
    {
        ModLog.Verbose($"EquipmentPatch.Forget: {Memory.Count} figure(s)");
        Memory.Clear();
        FigureColorsPatch.Forget();
    }

    internal static bool Prefix(VisEquipment __instance, ZNetView ___m_nview)
    {
        bool run;
        try
        {
            ZDO record = ___m_nview.GetZDO();
            run = record == null || Memory.IsDue(__instance.GetInstanceID(), record.DataRevision, Time.timeAsDouble);
            FiguresFeature.Equipment.Counter.Count(run);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"EquipmentPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(FiguresFeature.Equipment, ex);
            run = !LifecycleRules.IsAttached(FiguresFeature.Equipment.State);
        }

        if (RuleLog.Due("EquipmentPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EquipmentPatch", RuleLog.DetailSeconds, $"EquipmentPatch: the game's method runs={run}");
        }

        return run;
    }
}
