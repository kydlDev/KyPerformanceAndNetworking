// TrailCopyPatch.cs - The shape of a weapon trail goes away together with it (SAV-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The shape of a weapon trail goes away together with it (SAV-10).</summary>
[HarmonyPatch(typeof(MeleeWeaponTrail), "Start")]
internal static class TrailCopyPatch
{
    internal static void Postfix(GameObject ___m_trailObject, Mesh ___m_trailMesh)
    {
        try
        {
            CopyKeeper.Keep(___m_trailObject, ___m_trailMesh);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"TrailCopyPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MemoryFeature.Copies, ex);
        }

        if (RuleLog.Due("TrailCopyPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TrailCopyPatch", RuleLog.DetailSeconds, $"TrailCopyPatch: {___m_trailMesh}");
        }
    }
}
