// StationTestHooks.cs - the DrakesTestLab hooks of the scenes with smelters, fields and torches.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the scenes with smelters, fields and torches. They set back the time in the record of a
///     station or a plant, as if the player had been away for so long; the rest is the game's own way, or ours.
/// </summary>
internal static class StationTestHooks
{
    private const int PerRow = 10;

    private static readonly Action<Smelter, string, bool> QueueOre =
        AccessTools.MethodDelegate<Action<Smelter, string, bool>>(AccessTools.Method(typeof(Smelter), "QueueOre"));

    private static readonly Action<Smelter, float> SetFuel =
        AccessTools.MethodDelegate<Action<Smelter, float>>(AccessTools.Method(typeof(Smelter), "SetFuel"));

    private static readonly Func<Smelter, int> GetQueueSize =
        AccessTools.MethodDelegate<Func<Smelter, int>>(AccessTools.Method(typeof(Smelter), "GetQueueSize"));

    private static readonly Func<Smelter, float> GetFuel =
        AccessTools.MethodDelegate<Func<Smelter, float>>(AccessTools.Method(typeof(Smelter), "GetFuel"));

    /// Smelters with copper ore and coal that nobody was near for so many seconds. Returns how many.
    [TestHook("KyPerformanceAndNetworking.smelters")]
    private static int Smelters(int count, int ore, int fuel, float away)
    {
        long since = ZNet.instance.GetTime().AddSeconds(-away).Ticks;
        foreach (Vector3 at in Places(count, 6f, 8f))
        {
            GameObject made = SceneTestHooks.Put("smelter", at, at.y, 1, 0);
            var smelter = made.GetComponent<Smelter>();
            for (int i = 0; i < ore; i++)
            {
                QueueOre(smelter, "CopperOre", false);
            }

            SetFuel(smelter, fuel);
            made.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_startTime, since);
        }

        ModLog.Info($"StationTestHooks.Smelters: {count}, {ore} ore, {fuel} coal, {away} s ago");
        return count;
    }

    /// What is left in the smelters, all together: "ore 70, coal 140" (coal rounded, it burns away in small parts).
    [TestHook("KyPerformanceAndNetworking.smelterRest")]
    private static string SmelterRest()
    {
        List<Smelter> all = SceneTestHooks.Marked().Select(piece => piece.GetComponent<Smelter>())
            .Where(smelter => smelter != null).ToList();
        return $"ore {all.Sum(GetQueueSize)}, coal {all.Sum(smelter => Mathf.RoundToInt(GetFuel(smelter)))}";
    }

    /// A field whose plants have been ready for long. They grow on any ground. Returns how many were planted.
    [TestHook("KyPerformanceAndNetworking.ripeField")]
    private static int RipeField(string sapling, int count)
    {
        long since = ZNet.instance.GetTime().AddDays(-1d).Ticks;
        foreach (Vector3 at in Places(count, 2f, 6f))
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
        return UnityEngine.Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None)
            .Count(one => one.name.StartsWith(prefab));
    }

    /// Burning torches in front of the player. Returns how many.
    [TestHook("KyPerformanceAndNetworking.torches")]
    private static int Torches(int count)
    {
        foreach (Vector3 at in Places(count, 2.5f, 5f))
        {
            Fireplace fire = SceneTestHooks.Put("piece_groundtorch_wood", at, at.y, 1, 0).GetComponent<Fireplace>();
            fire.SetFuel(fire.m_maxFuel);
        }

        return count;
    }

    private static IEnumerable<Vector3> Places(int count, float side, float first)
    {
        Vector3 from = SceneTestHooks.PlaceHere();
        for (int i = 0; i < count; i++)
        {
            var at = new Vector3(from.x + (i % PerRow - PerRow / 2) * side, 0f, from.z + first + i / PerRow * side);
            at.y = ZoneSystem.instance.GetGroundHeight(at);
            yield return at;
        }
    }
}
