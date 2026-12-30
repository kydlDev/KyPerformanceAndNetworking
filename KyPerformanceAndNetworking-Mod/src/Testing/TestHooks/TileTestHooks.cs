// TileTestHooks.cs - the DrakesTestLab hooks for steps and ridges in the ground (FIX-31) and for guessed trees
// (REN-18).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.FarView.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Integrations.Harmony;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks for steps and ridges in the ground, and for guessed trees.</summary>
internal static class TileTestHooks
{
    private const int Row = 3;
    private const int Zones = Row * Row;
    private const int Percent = 100;
    private const float NearMetres = 10f;
    private const float SquaredReach = 4f;

    /// The highest step at the borders of the loaded tiles of ground, in millimetres (FIX-31): both tiles have the same
    /// points there, so it should be 0.
    [TestHook("KyPerformanceAndNetworking.borderStep")]
    private static int BorderStep()
    {
        var tiles = Heightmap.GetAllHeightmaps().Where(one => !one.IsDistantLod).ToList();
        float highest = 0f;
        foreach (Heightmap tile in tiles)
        {
            float side = tile.m_width * tile.m_scale;
            Vector3 middle = tile.transform.position;
            Heightmap east = tiles.Find(one =>
                (one.transform.position - middle - Vector3.right * side).sqrMagnitude < 1f);
            Heightmap north =
                tiles.Find(one => (one.transform.position - middle - Vector3.forward * side).sqrMagnitude < 1f);
            for (int i = 0; i <= tile.m_width; i++)
            {
                highest = Mathf.Max(highest,
                    east == null ? 0f : Mathf.Abs(tile.GetHeight(tile.m_width, i) - east.GetHeight(0, i)),
                    north == null ? 0f : Mathf.Abs(tile.GetHeight(i, tile.m_width) - north.GetHeight(i, 0)));
            }
        }

        ModLog.Info($"TileTestHooks.BorderStep: {highest:0.0000}m between {tiles.Count} tile(s)");
        return Mathf.RoundToInt(highest * Units.MsPerSecond);
    }

    /// By how much the paint of the ground at a tile border is stronger than one metre beside it, in thousandths. Snow
    /// and tilled ground are looked at, near the player.
    [TestHook("KyPerformanceAndNetworking.borderRidge")]
    private static int BorderRidge()
    {
        Vector3 here = Player.m_localPlayer.transform.position;
        float highest = 0f;
        foreach (Heightmap tile in Heightmap.GetAllHeightmaps()
                     .Where(one => !one.IsDistantLod && one.IsPointInside(here, NearMetres)))
        {
            for (int i = 0; i <= tile.m_width; i++)
            {
                highest = Mathf.Max(highest, tile.GetPaintMask(0, i).g - tile.GetPaintMask(1, i).g,
                    tile.GetPaintMask(i, 0).g - tile.GetPaintMask(i, 1).g);
            }
        }

        ModLog.Info($"TileTestHooks.BorderRidge: {highest:0.0000}");
        return Mathf.RoundToInt(highest * Units.MsPerSecond);
    }

    /// How many percent of the trees in the zone of the player and the eight around it were guessed within 2 m
    /// (REN-18).
    [TestHook("KyPerformanceAndNetworking.seedForest")]
    private static int SeedForestHits()
    {
        Vector2s middle = ZoneSystem.GetZone(Player.m_localPlayer.transform.position);
        var guessed = new List<(int Kind, Matrix4x4 At)>();
        for (int i = 0; i < Zones; i++)
        {
            var guess = new SeedForest(new Vector2s(middle.x + i % Row - 1, middle.y + i / Row - 1));
            while (guess.Step())
            {
                // kind after kind
            }

            guessed.AddRange(guess.Trees);
        }

        List<(int Kind, Vector3 At)> trees = RealTrees(middle);
        int hits = Hits(trees, guessed);
        ModLog.Info($"TileTestHooks.SeedForestHits: {hits} of {trees.Count} tree(s), {guessed.Count} guessed");
        for (int i = TreeGuessReport.IsDue() ? 0 : Zones; i < Zones; i++)
        {
            TreeGuessReport.Write(new Vector2s(middle.x + i % Row - 1, middle.y + i / Row - 1), guessed, trees);
        }

        if (trees.Count == 0)
        {
            ModLog.Info($"TileTestHooks.SeedForestHits: no tree beside {middle.x} {middle.y}, " +
                        $"{Object.FindObjectsByType<TreeBase>(FindObjectsSortMode.None).Length} tree(s) stand at all");
        }

        return trees.Count == 0 ? -1 : Percent * hits / trees.Count;
    }

    /// The same count for the trees that the copy of the game's own loop places (REN-18, the other way to guess).
    [TestHook("KyPerformanceAndNetworking.seedForestLoop")]
    private static int LoopForestHits()
    {
        Vector2s middle = ZoneSystem.GetZone(Player.m_localPlayer.transform.position);
        var guessed = Enumerable.Range(0, Zones)
            .SelectMany(i => VegetationLoopPatch.Guess(new Vector2s(middle.x + i % Row - 1, middle.y + i / Row - 1)))
            .ToList();
        List<(int Kind, Vector3 At)> trees = RealTrees(middle);
        int hits = Hits(trees, guessed);
        ModLog.Info($"TileTestHooks.LoopForestHits: {hits} of {trees.Count} tree(s), {guessed.Count} guessed");
        return trees.Count == 0 ? -1 : Percent * hits / trees.Count;
    }

    private static List<(int Kind, Vector3 At)> RealTrees(Vector2s middle)
    {
        var trees = Object.FindObjectsByType<TreeBase>(FindObjectsSortMode.None)
            .Select(one => (Kind: one.GetComponent<ZNetView>().GetZDO().GetPrefab(), At: one.transform.position))
            .Where(one => FarKinds.Of(one.Kind).Count > 0 && IsBeside(ZoneSystem.GetZone(one.At), middle)).ToList();
        ModLog.Verbose($"TileTestHooks.RealTrees: {trees.Count}");
        return trees;
    }

    private static int Hits(List<(int Kind, Vector3 At)> trees, List<(int Kind, Matrix4x4 At)> guessed)
    {
        int hits = trees.Count(tree => guessed.Exists(one =>
            one.Kind == tree.Kind && (one.At.GetPosition() - tree.At).sqrMagnitude < SquaredReach));
        ModLog.Verbose($"TileTestHooks.Hits: {hits}");
        return hits;
    }

    private static bool IsBeside(Vector2s one, Vector2s other)
    {
        ModLog.Verbose($"TileTestHooks.IsBeside: {one.x} {one.y}, {other.x} {other.y}");
        return Mathf.Abs(one.x - other.x) <= 1 && Mathf.Abs(one.y - other.y) <= 1;
    }
}
