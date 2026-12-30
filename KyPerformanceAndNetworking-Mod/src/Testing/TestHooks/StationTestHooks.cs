// StationTestHooks.cs - the DrakesTestLab hooks of the scenes with smelters, fields and torches.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the scenes with smelters, fields and torches. They set back the time in the record of a
///     station or a plant, as if the player had been away for so long; the rest is the game's own way, or ours.
/// </summary>
internal static class StationTestHooks
{
    private const float RowMetres = 60f;
    private const float LongAgo = 20000f;
    private const float PlantMetres = 1.25f;
    private const int PlantsPerRow = 20;
    private const float FirstRow = 5f;
    private const float FireMetres = 2.5f;
    private const int FiresPerRow = 10;

    private static readonly List<GameObject> Loose = new();

    private static readonly Action<Smelter, string, bool> QueueOre =
        AccessTools.MethodDelegate<Action<Smelter, string, bool>>(AccessTools.Method(typeof(Smelter), "QueueOre"));

    private static readonly Action<Smelter, float> SetFuel =
        AccessTools.MethodDelegate<Action<Smelter, float>>(AccessTools.Method(typeof(Smelter), "SetFuel"));

    private static readonly Func<Smelter, int> GetQueueSize =
        AccessTools.MethodDelegate<Func<Smelter, int>>(AccessTools.Method(typeof(Smelter), "GetQueueSize"));

    private static readonly Func<Smelter, int> GetProcessedQueueSize =
        AccessTools.MethodDelegate<Func<Smelter, int>>(AccessTools.Method(typeof(Smelter), "GetProcessedQueueSize"));

    private static readonly Func<Smelter, float> GetFuel =
        AccessTools.MethodDelegate<Func<Smelter, float>>(AccessTools.Method(typeof(Smelter), "GetFuel"));

    /// Stations of one kind, filled with the first thing they take, that nobody was near for so many seconds. The side
    /// is the distance between them in rows of 60 m, the first row stands so many metres in front of the player.
    /// Returns how many.
    [TestHook("KyPerformanceAndNetworking.stations")]
    private static int Stations(string prefab, int count, int amount, int fuel, float away, float side, float first)
    {
        long since = Ago(away);
        foreach (Vector3 at in Places(count, side, first, Mathf.RoundToInt(RowMetres / side)))
        {
            GameObject made = SceneTestHooks.Put(prefab, at, at.y, 1, 0);
            Smelter station = made.GetComponent<Smelter>();
            string input = station.m_conversion[0].m_from.name;
            for (int i = 0; i < amount; i++)
            {
                QueueOre(station, input, false);
            }

            if (station.m_maxFuel > 0)
            {
                SetFuel(station, fuel);
            }

            made.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_startTime, since);
        }

        ModLog.Info($"StationTestHooks.Stations: {count} {prefab}, {amount} thing(s) in each, {fuel} fuel, {away} s " +
                    $"ago");
        return count;
    }

    /// What is left in the stations of one kind, all together: "input 70, fuel 140" (fuel rounded).
    [TestHook("KyPerformanceAndNetworking.stationRest")]
    private static string StationRest(string prefab)
    {
        List<Smelter> all = AllOf(prefab);
        return $"input {all.Sum(GetQueueSize)}, fuel {all.Sum(one => Mathf.RoundToInt(GetFuel(one)))}";
    }

    /// How many products exist: on the ground, in the bag, and in stations that collect them for a stack.
    [TestHook("KyPerformanceAndNetworking.products")]
    private static int Products(string prefab, string product)
    {
        return SceneTestHooks.ItemTotal(product) + AllOf(prefab).Sum(GetProcessedQueueSize);
    }

    /// What went in and what came out of the stations of one kind, together: nothing may be lost or doubled.
    [TestHook("KyPerformanceAndNetworking.inAndOut")]
    private static int InAndOut(string prefab, string product)
    {
        return Products(prefab, product) + AllOf(prefab).Sum(GetQueueSize);
    }

    /// Wind of a fixed strength, 0 to 1; below 0 the weather decides again. It takes some seconds to change.
    [TestHook("KyPerformanceAndNetworking.wind")]
    internal static string Wind(float strength)
    {
        if (strength < 0f)
        {
            EnvMan.instance.ResetDebugWind();
        }
        else
        {
            EnvMan.instance.SetDebugWind(0f, strength);
        }

        return $"wind {EnvMan.instance.GetWindIntensity():0.00}";
    }

    /// The strength of the wind now, in hundredths.
    [TestHook("KyPerformanceAndNetworking.windNow")]
    private static int WindNow()
    {
        return Mathf.RoundToInt(EnvMan.instance.GetWindIntensity() * Units.Percent);
    }

    /// The least power of all windmills of the scene, in hundredths: walls around one slow it down.
    [TestHook("KyPerformanceAndNetworking.millPower")]
    private static int MillPower()
    {
        return AllOf("windmill").Min(mill => Mathf.RoundToInt(mill.m_windmill.GetPowerOutput() * Units.Percent));
    }

    /// Things that can be picked, side by side. Returns how many were placed.
    [TestHook("KyPerformanceAndNetworking.pickableField")]
    private static int PickableField(string prefab, int count, float first)
    {
        foreach (Vector3 at in Places(count, PlantMetres, first, PlantsPerRow))
        {
            Loose.Add(SceneTestHooks.Marked(Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), at,
                Quaternion.identity)));
        }

        return count;
    }

    /// How many lights burn on the things that were placed with pickableField.
    [TestHook("KyPerformanceAndNetworking.fieldLights")]
    private static int FieldLights()
    {
        return Loose.Where(one => one != null).SelectMany(one => one.GetComponentsInChildren<Light>())
            .Count(light => light.enabled);
    }

    /// Takes the things of pickableField and everything that grew away. Returns how many.
    [TestHook("KyPerformanceAndNetworking.clearField")]
    private static int ClearField(string grown)
    {
        var all = Loose.Where(one => one != null).Concat(Object
            .FindObjectsByType<Pickable>(FindObjectsSortMode.None).Where(one => one.name.StartsWith(grown))
            .Select(one => one.gameObject)).Distinct().ToList();
        foreach (GameObject one in all)
        {
            one.GetComponent<ZNetView>().ClaimOwnership();
            ZNetScene.instance.Destroy(one);
        }

        Loose.Clear();
        return all.Count;
    }

    /// A field whose plants have been ready for long. They grow on any ground. Returns how many were planted.
    [TestHook("KyPerformanceAndNetworking.ripeField")]
    private static int RipeField(string sapling, int count)
    {
        long since = Ago(LongAgo);
        foreach (Vector3 at in Places(count, PlantMetres, FirstRow, PlantsPerRow))
        {
            GameObject made = SceneTestHooks.Put(sapling, at, at.y, 1, 0);
            made.GetComponent<Plant>().m_needCultivatedGround = false;
            made.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_plantTime, since);
        }

        return count;
    }

    /// How many plants of the field are not grown yet.
    [TestHook("KyPerformanceAndNetworking.stillGrowing")]
    private static int StillGrowing()
    {
        return SceneTestHooks.Marked().Count(piece => piece.GetComponent<Plant>() != null);
    }

    /// How many things that can be picked, of one kind, are there: the grown field.
    [TestHook("KyPerformanceAndNetworking.pickables")]
    private static int Pickables(string prefab)
    {
        return Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None)
            .Count(one => one.name.StartsWith(prefab));
    }

    /// Burning torches in front of the player. Returns how many.
    [TestHook("KyPerformanceAndNetworking.torches")]
    private static int Torches(int count)
    {
        return Fires("piece_groundtorch_wood", count);
    }

    /// Burning fires or lamps of one kind in front of the player. Returns how many.
    [TestHook("KyPerformanceAndNetworking.fires")]
    private static int Fires(string prefab, int count)
    {
        foreach (Vector3 at in Places(count, FireMetres, FirstRow, FiresPerRow))
        {
            // the ones of the Mistlands burn without wood
            if (SceneTestHooks.Put(prefab, at, at.y, 1, 0).TryGetComponent(out Fireplace fire))
            {
                fire.SetFuel(fire.m_maxFuel);
            }
        }

        return count;
    }

    // the lab's world is new, so its clock goes on by whole days until that time exists
    private static long Ago(float seconds)
    {
        while (ZNet.instance.GetTimeSeconds() < seconds + 1d)
        {
            ZNet.instance.SetNetTime(ZNet.instance.GetTimeSeconds() + EnvMan.instance.m_dayLengthSec);
        }

        return ZNet.instance.GetTime().AddSeconds(-seconds).Ticks;
    }

    private static List<Smelter> AllOf(string prefab)
    {
        return SceneTestHooks.Marked().Where(piece => piece.name.StartsWith(prefab))
            .Select(piece => piece.GetComponent<Smelter>()).ToList();
    }

    private static IEnumerable<Vector3> Places(int count, float side, float first, int perRow)
    {
        Vector3 from = SceneTestHooks.PlaceHere();
        for (int i = 0; i < count; i++)
        {
            var at = new Vector3(from.x + SceneTestHooks.InRow(i, count, perRow) * side, 0f,
                from.z + first + i / perRow * side);
            at.y = ZoneSystem.instance.GetGroundHeight(at);
            yield return at;
        }
    }
}
