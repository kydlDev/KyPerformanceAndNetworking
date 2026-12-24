// PlaceAppearsPatch.cs - A place with its rocks and walls appears: path maps must be built again (SIM-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A place with its rocks and walls appears: path maps must be built again (SIM-11).</summary>
[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.SpawnProxyLocation))]
internal static class PlaceAppearsPatch
{
    // the largest places reach a little into the next zone
    private const float Half = 40f;

    internal static void Postfix(Vector3 pos)
    {
        try
        {
            PathMaps.Changed(pos, Half);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PlaceAppearsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Paths, ex);
        }

        ModLog.Verbose($"PlaceAppearsPatch: at {pos}");
    }
}
