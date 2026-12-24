// DepositCopyPatch.cs - The shape of a deposit goes away together with it (SAV-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The shape of a deposit goes away together with it (SAV-10).</summary>
[HarmonyPatch(typeof(MineRock5), "Awake")]
internal static class DepositCopyPatch
{
    internal static void Postfix(MineRock5 __instance, MeshFilter ___m_meshFilter)
    {
        try
        {
            // a shape that several deposits share outlives each of them (REN-03)
            if (!SharedDeposits.IsShared(___m_meshFilter.sharedMesh))
            {
                CopyKeeper.Keep(__instance.gameObject, ___m_meshFilter.sharedMesh);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"DepositCopyPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MemoryFeature.Copies, ex);
        }

        if (RuleLog.Due("DepositCopyPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositCopyPatch", RuleLog.DetailSeconds, $"DepositCopyPatch: {__instance.name}");
        }
    }
}
