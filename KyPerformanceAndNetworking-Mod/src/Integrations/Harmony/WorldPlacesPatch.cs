// WorldPlacesPatch.cs - The search for the places of a new world runs without waiting between two kinds (STR-39).

using System;
using System.Collections;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The search for the places of a new world runs without waiting between two kinds (STR-39).</summary>
[HarmonyPatch(typeof(ZoneSystem), "GenerateLocationsTimeSliced", new Type[0])]
internal static class WorldPlacesPatch
{
    internal static void Postfix(ref IEnumerator __result)
    {
        __result = WorldPlaces.Whole(__result);
        ModLog.Verbose($"WorldPlacesPatch: the search is ours={__result != null}");
    }
}
