// GroundTestHooks.cs - the DrakesTestLab hooks that raise a piece of ground and read how high it is.

using System;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that raise a piece of ground and read how high it is. Nothing of it is stored.
/// </summary>
internal static class GroundTestHooks
{
    // so many points around the middle, so that the middle itself is flat
    private const float Around = 4f;

    private static readonly AccessTools.FieldRef<TerrainComp, float[]> Raised =
        AccessTools.FieldRefAccess<TerrainComp, float[]>("m_levelDelta");

    private static readonly AccessTools.FieldRef<TerrainComp, bool[]> Changed =
        AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedHeight");

    // the game's own method for a hoe: where, how wide, how much, square, how steep
    private static readonly Action<TerrainComp, Vector3, float, float, bool, float> Raise =
        AccessTools.MethodDelegate<Action<TerrainComp, Vector3, float, float, bool, float>>(
            AccessTools.Method(typeof(TerrainComp), "RaiseTerrain"));

    private static Heightmap _land;
    private static TerrainComp _changes;
    private static float[] _raisedBefore;
    private static bool[] _changedBefore;
    private static float _heightBefore;
    private static bool _made;

    /// The middle of the next zone is chosen and remembered as it is. Returns whether it can be raised.
    [TestHook("KyPerformanceAndNetworking.groundChoose")]
    private static bool GroundChoose()
    {
        Vector3 place = Player.m_localPlayer.transform.position + new Vector3(0f, 0f, ZoneSystem.c_ZoneSize);
        _land = Heightmap.FindHeightmap(place) ?? throw new InvalidOperationException($"no land at {place}");
        _heightBefore = Height();
        _made = TerrainComp.FindTerrainCompiler(_land.transform.position) == null;
        _changes = _land.GetAndCreateTerrainCompiler();
        _raisedBefore = (float[])Raised(_changes).Clone();
        _changedBefore = (bool[])Changed(_changes).Clone();
        return _raisedBefore.Length > 0;
    }

    /// It is raised by up to so many metres from where it is now, by the game's own method. Returns them.
    [TestHook("KyPerformanceAndNetworking.groundRaise")]
    private static int GroundRaise(int metres)
    {
        Vector3 place = _land.transform.position;
        place.y = Height();
        Raise(_changes, place, Around, metres, true, 0f);
        _land.Poke(1);
        return metres;
    }

    /// How many metres the ground is higher now than before.
    [TestHook("KyPerformanceAndNetworking.groundHigher")]
    private static int GroundHigher()
    {
        int higher = Mathf.RoundToInt(Height() - _heightBefore);
        Patches who = Harmony.GetPatchInfo(AccessTools.Method(typeof(TerrainComp), "ApplyToHeightmap"));
        ModLog.Info($"GroundTestHooks.GroundHigher: {_heightBefore:0.00} before, returns {higher}, the limit is " +
                    $"changed by: {(who == null ? "nobody" : string.Join(", ", who.Owners))}");
        return higher;
    }

    /// The ground is as it was, and may be raised again. Returns whether it can be.
    [TestHook("KyPerformanceAndNetworking.groundAgain")]
    private static bool GroundAgain()
    {
        Array.Copy(_raisedBefore, Raised(_changes), _raisedBefore.Length);
        Array.Copy(_changedBefore, Changed(_changes), _changedBefore.Length);
        _land.Poke(1);
        return Raised(_changes).Length > 0;
    }

    /// The ground is as it was. Returns whether our object for it had to be taken away.
    [TestHook("KyPerformanceAndNetworking.groundBack")]
    private static bool GroundBack()
    {
        GroundAgain();
        if (_made)
        {
            _changes.GetComponent<ZNetView>().ClaimOwnership();
            ZNetScene.instance.Destroy(_changes.gameObject);
        }

        return _made;
    }

    private static float Height()
    {
        _land.GetWorldHeight(_land.transform.position, out float height);
        return height;
    }
}
