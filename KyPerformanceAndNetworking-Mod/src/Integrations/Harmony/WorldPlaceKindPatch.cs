// WorldPlaceKindPatch.cs - The search for one kind of place begins (STR-39).

using System.Diagnostics;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The search for one kind of place begins (STR-39).</summary>
[HarmonyPatch(typeof(ZoneSystem), "GenerateLocationsTimeSliced", typeof(ZoneSystem.ZoneLocation), typeof(Stopwatch),
    typeof(ZPackage))]
internal static class WorldPlaceKindPatch
{
    internal static void Prefix(ZoneSystem.ZoneLocation location)
    {
        WorldPlaces.Begin(location);
        ModLog.Verbose($"WorldPlaceKindPatch: {location.m_prefab.name}");
    }
}
