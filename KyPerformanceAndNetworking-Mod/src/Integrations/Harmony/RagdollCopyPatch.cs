// RagdollCopyPatch.cs - The material of a dead creature goes away together with it (SAV-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The material of a dead creature goes away together with it (SAV-10).</summary>
[HarmonyPatch(typeof(Ragdoll), "Awake")]
internal static class RagdollCopyPatch
{
    // creatures with stars share their material with others of the same kind: those are left alone
    internal static void Postfix(Ragdoll __instance)
    {
        try
        {
            if (__instance.m_mainModel != null && __instance.GetComponent<LevelEffects>() == null)
            {
                CopyKeeper.Keep(__instance.gameObject, __instance.m_mainModel.sharedMaterial);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RagdollCopyPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MemoryFeature.Copies, ex);
        }

        if (RuleLog.Due("RagdollCopyPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RagdollCopyPatch", RuleLog.DetailSeconds, $"RagdollCopyPatch: {__instance.name}");
        }
    }
}
