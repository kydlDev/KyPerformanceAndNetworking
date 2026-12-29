// WorldPlaceTestHooks.cs - the DrakesTestLab hooks that find all places of the world again and compare them (STR-39).

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that find all places of the world again and compare them (STR-39). The game forgets those
///     nobody has been to and looks for them from the start, with the same dice.
/// </summary>
internal static class WorldPlaceTestHooks
{
    private static readonly Dictionary<Vector2s, (string Name, Vector3 At)> Before = new();

    private static readonly AccessTools.FieldRef<ZoneSystem, bool> Found =
        AccessTools.FieldRefAccess<ZoneSystem, bool>("m_locationsGenerated");

    private static readonly Stopwatch Clock = new();
    private static bool _searching;
    private static double _firstSeconds;

    /// All places are looked for again. Returns whether the search runs.
    [TestHook("KyPerformanceAndNetworking.placesSearch")]
    private static bool PlacesSearch()
    {
        _searching = true;
        Clock.Restart();
        Found(ZoneSystem.instance) = false;
        ZoneSystem.instance.GenerateLocationsCompleted += Done;
        ZoneSystem.instance.GenerateLocations();
        return _searching;
    }

    /// Is the search over?
    [TestHook("KyPerformanceAndNetworking.placesFound")]
    private static bool PlacesFound()
    {
        return !_searching && ZoneSystem.instance.LocationsGenerated;
    }

    /// Keeps where every place is, and how long the search took. Returns how many places.
    [TestHook("KyPerformanceAndNetworking.placesRemember")]
    private static int PlacesRemember()
    {
        Before.Clear();
        foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> one in ZoneSystem.instance.m_locationInstances)
        {
            Before[one.Key] = (one.Value.m_location.m_prefab.name, one.Value.m_position);
        }

        _firstSeconds = Clock.Elapsed.TotalSeconds;
        ModLog.Info($"WorldPlaceTestHooks.PlacesRemember: {Before.Count} places in {_firstSeconds:0.0} s");
        return Before.Count;
    }

    /// How many places are not exactly where they were, or missing, or new.
    [TestHook("KyPerformanceAndNetworking.placesDiffer")]
    private static int PlacesDiffer()
    {
        Dictionary<Vector2s, ZoneSystem.LocationInstance> now = ZoneSystem.instance.m_locationInstances;
        int same = now.Count(one => Before.TryGetValue(one.Key, out (string Name, Vector3 At) old) &&
                                    old.Name == one.Value.m_location.m_prefab.name &&
                                    old.At.Equals(one.Value.m_position));
        int differ = Before.Count + now.Count - 2 * same;
        ModLog.Info($"WorldPlaceTestHooks.PlacesDiffer: {same} the same of {Before.Count} and {now.Count}, returns " +
                    $"{differ}");
        return differ;
    }

    /// How long the last search took, in percent of the one that was remembered.
    [TestHook("KyPerformanceAndNetworking.placesPercent")]
    private static int PlacesPercent()
    {
        int percent = Mathf.RoundToInt((float)(100d * Clock.Elapsed.TotalSeconds / _firstSeconds));
        ModLog.Info($"WorldPlaceTestHooks.PlacesPercent: {Clock.Elapsed.TotalSeconds:0.0} after {_firstSeconds:0.0} " +
                    $"s, returns {percent}");
        return percent;
    }

    private static void Done()
    {
        Clock.Stop();
        ZoneSystem.instance.GenerateLocationsCompleted -= Done;
        _searching = false;
    }
}
