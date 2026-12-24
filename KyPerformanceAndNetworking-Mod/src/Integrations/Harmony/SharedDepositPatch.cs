// SharedDepositPatch.cs - Undamaged deposits of one kind share one shape (REN-03).

using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Undamaged deposits of one kind share one shape (REN-03).</summary>
[HarmonyPatch(typeof(MineRock5), "UpdateMesh")]
internal static class SharedDepositPatch
{
    internal static bool Prefix(MineRock5 __instance, IList ___m_hitAreas, MeshFilter ___m_meshFilter,
        MeshRenderer ___m_meshRenderer, List<Renderer> ___m_extraRenderers, out Mesh __state)
    {
        bool run = true;
        __state = null;
        try
        {
            __state = SharedDeposits.Find(__instance, ___m_hitAreas, ___m_meshRenderer);
            run = __state == null || CheckMode.GameRunsToo(MiningFeature.SameShapes);
            if (run)
            {
                SharedDeposits.GiveOwn(__instance.gameObject, ___m_meshFilter);
            }
            else
            {
                SharedDeposits.Use(__instance, __state, ___m_hitAreas, ___m_meshFilter, ___m_meshRenderer,
                    ___m_extraRenderers);
            }
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"SharedDepositPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MiningFeature.SameShapes, ex);
        }

        ModLog.Verbose($"SharedDepositPatch: {__instance.name}, returns {run}");
        return run;
    }

    internal static void Postfix(MineRock5 __instance, IList ___m_hitAreas, MeshFilter ___m_meshFilter,
        MeshRenderer ___m_meshRenderer, bool __runOriginal, Mesh __state)
    {
        try
        {
            Mesh built = ___m_meshFilter.sharedMesh;
            if (__state != null && CheckMode.CanCompare(MiningFeature.SameShapes, __runOriginal))
            {
                bool same = built.vertexCount == __state.vertexCount && built.subMeshCount == __state.subMeshCount &&
                            Vector3.Distance(built.bounds.size, __state.bounds.size) < 0.05f;
                MiningFeature.SameShapes.Compare(same, $"{__instance.name}, {__state.vertexCount} point(s), game " +
                                                       $"{built.vertexCount}");
            }

            if (__runOriginal)
            {
                SharedDeposits.Remember(__instance, ___m_hitAreas, ___m_meshFilter, ___m_meshRenderer);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SharedDepositPatch.Postfix: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MiningFeature.SameShapes, ex);
        }

        ModLog.Verbose($"SharedDepositPatch.Postfix: {__instance.name}, joined by the game={__runOriginal}");
    }
}
