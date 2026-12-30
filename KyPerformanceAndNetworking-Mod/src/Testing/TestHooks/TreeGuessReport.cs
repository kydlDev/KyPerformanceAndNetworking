// TreeGuessReport.cs - writes into the log where the guessed trees of a zone leave the real ones (REN-18).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>Where do the guessed trees leave the real ones, kind for kind (REN-18)?</summary>
internal static class TreeGuessReport
{
    private const float SquaredReach = 4f;
    private const float Above = 50f;
    private const float Down = 100f;
    private const float Again = 70f;

    private static float _written = float.MinValue;

    // the test asks again and again until its time is up: once in that time is enough for the log
    internal static bool IsDue()
    {
        bool due = Time.realtimeSinceStartup - _written > Again;
        _written = due ? Time.realtimeSinceStartup : _written;
        ModLog.Verbose($"TreeGuessReport.IsDue: {due}");
        return due;
    }

    internal static void Write(Vector2s zone, List<(int Kind, Matrix4x4 At)> guessed,
        List<(int Kind, Vector3 At)> real)
    {
        var here = real.Where(one => ZoneSystem.GetZone(one.At).Equals(zone)).ToList();
        guessed = guessed.Where(one => ZoneSystem.GetZone(one.At.GetPosition()).Equals(zone)).ToList();
        int[] kinds = guessed.Select(one => one.Kind).Concat(here.Select(one => one.Kind)).Distinct().ToArray();
        foreach (int kind in kinds)
        {
            Kind(zone, kind, guessed.Where(one => one.Kind == kind).Select(one => one.At.GetPosition()).ToList(),
                here.Where(one => one.Kind == kind).Select(one => one.At).ToList());
        }

        ModLog.Info($"TreeGuessReport.Write: zone {zone.x} {zone.y}, {kinds.Length} kind(s)");
    }

    private static void Kind(Vector2s zone, int kind, List<Vector3> guessed, List<Vector3> real)
    {
        ZoneSystem.ZoneVegetation rule =
            ZoneSystem.instance.m_vegetation.FirstOrDefault(one =>
                one.m_enable && one.m_prefab.name.GetStableHashCode() == kind);
        int hits = real.Count(tree => guessed.Exists(one => (one - tree).sqrMagnitude < SquaredReach));
        int flat = real.Count(tree => guessed.Exists(one => Utils.DistanceXZ(one, tree) * Utils.DistanceXZ(one, tree) <
                                                            SquaredReach));
        int first = guessed.FindIndex(one => !real.Exists(tree => Utils.DistanceXZ(one, tree) < 1f));
        ModLog.Info($"TreeGuessReport.Kind: zone {zone.x} {zone.y}, {rule?.m_prefab.name ?? "no rule"} " +
                    $"(block={rule?.m_blockCheck}, tilt={rule?.m_chanceToUseGroundTilt}, " +
                    $"delta={rule?.m_terrainDeltaRadius}, mask={rule?.m_minVegetation}-{rule?.m_maxVegetation}, " +
                    $"forced={rule?.m_forcePlacement}): real {real.Count}, guessed {guessed.Count}, hit {hits}, hit " +
                    $"without height {flat}, first wrong {first}" +
                    (first < 0 || rule == null ? string.Empty : $", there: {There(rule, guessed[first])}"));
    }

    // what would the game have said about this spot?
    private static string There(ZoneSystem.ZoneVegetation rule, Vector3 at)
    {
        Vector3 ground = at;
        ZoneSystem.instance.GetGroundData(ref ground, out _, out Heightmap.Biome biome, out _, out Heightmap map);
        string blocked = Physics.Raycast(at + Vector3.up * Above, Vector3.down, out RaycastHit hit, Down,
            LayerMask.GetMask("Default", "static_solid", "Default_small", "piece"))
            ? hit.collider.transform.root.name
            : "nothing";
        float mask = map == null ? -1f : map.GetVegetationMask(ground);
        string said = $"under it {blocked}, ground {ground.y - at.y + rule.m_groundOffset:0.00} m off, biome " +
                      $"{biome}, mask {mask:0.00}";
        ModLog.Info($"TreeGuessReport.There: {said}");
        return said;
    }
}
