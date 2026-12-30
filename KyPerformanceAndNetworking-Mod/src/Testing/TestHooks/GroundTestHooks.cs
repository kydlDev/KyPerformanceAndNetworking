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
    private const int Around = 3;

    private static readonly AccessTools.FieldRef<TerrainComp, float[]> Raised =
        AccessTools.FieldRefAccess<TerrainComp, float[]>("m_levelDelta");

    private static readonly AccessTools.FieldRef<TerrainComp, bool[]> Changed =
        AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedHeight");

    private static readonly AccessTools.FieldRef<TerrainComp, int> Width =
        AccessTools.FieldRefAccess<TerrainComp, int>("m_width");

    private static Heightmap _land;
    private static TerrainComp _changes;
    private static float[] _raisedBefore;
    private static bool[] _changedBefore;
    private static float _heightBefore;
    private static bool _made;

    /// The middle of the next zone is raised by so many metres, as if a player had done it. Returns them.
    [TestHook("KyPerformanceAndNetworking.groundRaise")]
    private static int GroundRaise(int metres)
    {
        Vector3 place = Player.m_localPlayer.transform.position + new Vector3(0f, 0f, ZoneSystem.c_ZoneSize);
        _land = Heightmap.FindHeightmap(place) ?? throw new InvalidOperationException($"no land at {place}");
        _heightBefore = Height();
        _made = TerrainComp.FindTerrainCompiler(_land.transform.position) == null;
        _changes = _land.GetAndCreateTerrainCompiler();
        _raisedBefore = (float[])Raised(_changes).Clone();
        _changedBefore = (bool[])Changed(_changes).Clone();
        int points = Width(_changes) + 1;
        int middle = points / 2;
        for (int north = middle - Around; north <= middle + Around; north++)
        {
            for (int east = middle - Around; east <= middle + Around; east++)
            {
                Raised(_changes)[north * points + east] = metres;
                Changed(_changes)[north * points + east] = true;
            }
        }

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

    /// The ground is as it was. Returns whether our object for it had to be taken away.
    [TestHook("KyPerformanceAndNetworking.groundBack")]
    private static bool GroundBack()
    {
        Array.Copy(_raisedBefore, Raised(_changes), _raisedBefore.Length);
        Array.Copy(_changedBefore, Changed(_changes), _changedBefore.Length);
        _land.Poke(1);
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
