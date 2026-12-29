// EquipmentSumsPatch.cs - What worn things change is added up without looking up each field by its name (SIM-38).

using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What worn things change is added up without looking up each field by its name (SIM-38).</summary>
[HarmonyPatch(typeof(Player), "UpdateModifiers")]
internal static class EquipmentSumsPatch
{
    internal static bool Prefix(Player __instance, float[] ___m_equipmentModifierValues,
        FieldInfo[] ___s_equipmentModifierSourceFields, out float[] __state)
    {
        bool run = true;
        __state = null;
        try
        {
            bool filled = EquipmentSums.Fill(__instance, ___s_equipmentModifierSourceFields,
                ___m_equipmentModifierValues);
            bool check = filled && CheckMode.GameRunsToo(FiguresFeature.Sums);
            __state = check ? ___m_equipmentModifierValues.ToArray() : null;
            run = !filled || check;
            FiguresFeature.Sums.Counter.Count(run);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"EquipmentSumsPatch: the game adds up as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(FiguresFeature.Sums, ex);
        }

        if (RuleLog.Due("EquipmentSumsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EquipmentSumsPatch", RuleLog.DetailSeconds, $"EquipmentSumsPatch: returns {run}");
        }

        return run;
    }

    internal static void Postfix(float[] ___m_equipmentModifierValues, float[] __state, bool __runOriginal)
    {
        bool compares = __state != null && CheckMode.CanCompare(FiguresFeature.Sums, __runOriginal);
        if (compares)
        {
            FiguresFeature.Sums.Compare(__state.SequenceEqual(___m_equipmentModifierValues),
                $"{string.Join("/", __state)} instead of {string.Join("/", ___m_equipmentModifierValues)}");
        }

        if (RuleLog.Due("EquipmentSumsPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EquipmentSumsPatch.Postfix", RuleLog.DetailSeconds,
                $"EquipmentSumsPatch.Postfix: compares={compares}");
        }
    }
}
