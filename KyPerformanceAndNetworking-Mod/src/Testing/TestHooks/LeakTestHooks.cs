// LeakTestHooks.cs - the DrakesTestLab hooks for memory that the game does not give back (tar pits, snow).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks for memory that the game does not give back (tar pits, snow).</summary>
internal static class LeakTestHooks
{
    private const int Points = 200;
    private const float Aside = 40f;
    private static readonly List<GameObject> Pits = new();

    /// From now on Unity's warnings about short-lived memory that lives too long are counted.
    [TestHook("KyPerformanceAndNetworking.leaksBegin")]
    private static int LeaksBegin()
    {
        UnityWarnings.Begin();
        return UnityWarnings.Count;
    }

    /// How many of these warnings came since leaksBegin.
    [TestHook("KyPerformanceAndNetworking.leaks")]
    private static int Leaks()
    {
        ModLog.Info($"LeakTestHooks.Leaks: {UnityWarnings.Count} warning(s)");
        return UnityWarnings.Count;
    }

    /// One of each kind of tar pit appears beside the player. Returns how many.
    [TestHook("KyPerformanceAndNetworking.tarCome")]
    private static int TarCome()
    {
        Vector3 here = Player.m_localPlayer.transform.position + Vector3.right * Aside;
        Pits.AddRange(ZNetScene.instance.m_prefabs.Where(one => one != null && one.GetComponent<LiquidVolume>() != null)
            .Select(one => Object.Instantiate(one, here, Quaternion.identity)));
        ModLog.Info($"LeakTestHooks.TarCome: {Pits.Count} tar pit(s)");
        return Pits.Count;
    }

    /// They disappear again. Returns how many are left.
    [TestHook("KyPerformanceAndNetworking.tarGo")]
    private static int TarGo()
    {
        Pits.Where(one => one != null).ToList().ForEach(ZNetScene.instance.Destroy);
        ModLog.Info($"LeakTestHooks.TarGo: {Pits.Count} tar pit(s) taken away");
        Pits.Clear();
        return Pits.Count;
    }

    /// Snow begins to settle on changed ground, and the land disappears in the next moment: the game stops the work on
    /// it the same way. Returns the number of points that were asked for.
    [TestHook("KyPerformanceAndNetworking.snowStops")]
    private static int SnowStops()
    {
        TerrainComp ground = Heightmap.FindHeightmap(Player.m_localPlayer.transform.position)
            .GetAndCreateTerrainCompiler();
        bool[] changed = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedPaint")(ground);
        bool[] settled = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_snowSettled")(ground);
        bool[] changedBefore = (bool[])changed.Clone();
        bool[] settledBefore = (bool[])settled.Clone();
        for (int i = 0; i < Points; i++)
        {
            changed[i] = true;
            settled[i] = false;
        }

        var work = (IEnumerator)AccessTools.Method(typeof(TerrainComp), "IncrementSnowMask")
            .Invoke(ground, new object[] { 0f });
        bool waits = work.MoveNext();
        Array.Copy(changedBefore, changed, changed.Length);
        Array.Copy(settledBefore, settled, settled.Length);
        ModLog.Info($"LeakTestHooks.SnowStops: {Points} point(s), waits={waits}, and is never asked again");
        return waits ? Points : 0;
    }
}
