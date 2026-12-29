// RealFarmTestHooks.cs - the DrakesTestLab hooks of a farm that already stands in the world of a server.

using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of a farm that already stands in the world of a server: a copy of the user's own world,
///     where he had 2 to 10 frames a second (2026-12-25).
/// </summary>
internal static class RealFarmTestHooks
{
    private const float AboveGround = 2f;

    /// Through a portal to a place of the world, looking north. Returns whether the way there began.
    [TestHook("KyPerformanceAndNetworking.goTo")]
    private static bool GoTo(float x, float z)
    {
        var at = new Vector3(x, 0f, z);
        at.y = WorldGenerator.instance.GetHeight(x, z) + AboveGround;
        bool goes = Player.m_localPlayer.TeleportTo(at, Quaternion.identity, true);
        ModLog.Info($"RealFarmTestHooks.GoTo: {at}, returns {goes}");
        return goes;
    }

    /// What is around the player now: objects, pieces and animals, and how many of them this PC runs.
    [TestHook("KyPerformanceAndNetworking.whatIsHere")]
    private static string WhatIsHere()
    {
        var animals = Character.GetAllCharacters().Where(one => !one.IsPlayer()).ToList();
        string[] kinds = animals.GroupBy(one => one.name.Replace("(Clone)", "")).OrderByDescending(kind => kind.Count())
            .Select(kind => $"{kind.Key} {kind.Count()}").ToArray();
        int mine = animals.Count(one => one.IsOwner());
        string text = $"objects {ZNetScene.instance.NrOfInstances()}, pieces {WearNTear.GetAllInstances().Count}, " +
                      $"animals {animals.Count} of which {mine} run here: {string.Join(", ", kinds)}";
        ModLog.Info($"RealFarmTestHooks.WhatIsHere: {text}");
        return text;
    }
}
