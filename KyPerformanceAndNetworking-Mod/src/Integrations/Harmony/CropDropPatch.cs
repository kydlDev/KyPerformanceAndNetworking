// CropDropPatch.cs - A harvested crop goes into the inventory; what does not fit falls to the ground (OPT-05).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A harvested crop goes into the inventory; what does not fit falls to the ground (OPT-05).</summary>
[HarmonyPatch(typeof(Pickable), "Drop")]
internal static class CropDropPatch
{
    internal static bool Prefix(GameObject prefab, int stack)
    {
        bool fall = true;
        try
        {
            fall = !CropPickup.Take(prefab, stack);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"CropDropPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Harvest, ex);
        }

        ModLog.Verbose($"CropDropPatch: {prefab.name}, returns {fall}");
        return fall;
    }
}
