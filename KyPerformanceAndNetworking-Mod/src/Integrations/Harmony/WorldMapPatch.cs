// WorldMapPatch.cs - The picture of the world map is calculated on several cores (STR-20).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The picture of the world map is calculated on several cores (STR-20).</summary>
[HarmonyPatch(typeof(Minimap), "GenerateWorldMap")]
internal static class WorldMapPatch
{
    internal static bool Prefix(Minimap __instance, Texture2D ___m_forestMaskTexture, Texture2D ___m_mapTexture,
        Texture2D ___m_heightTexture)
    {
        bool run = true;
        try
        {
            run = !WorldMapPicture.TryMake(__instance, ___m_forestMaskTexture, ___m_mapTexture, ___m_heightTexture);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"WorldMapPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.WorldMap, ex);
        }

        ModLog.Verbose($"WorldMapPatch: returns {run}");
        return run;
    }
}
