// WorldTestHooks.cs - the DrakesTestLab hooks for bad lines, for comparing two states of a world, and for steps in the
// ground (T-302, T-303, FIX-31).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for bad lines, for comparing two states of a world, and for steps in the ground.
/// </summary>
internal static class WorldTestHooks
{
    private const int Seed = 7;

    private static readonly AccessTools.FieldRef<ZRpc, ISocket> SocketOf =
        AccessTools.FieldRefAccess<ZRpc, ISocket>("m_socket");

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Records =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

    private static readonly Dictionary<string, Dictionary<ZDOID, (string Content, int Kind)>> Notes = new();

    /// Every connection gets a bad line both ways: delay and unevenness in ms, loss in percent, KB a second (0 = no
    /// limit). Returns how many connections.
    [TestHook("KyPerformanceAndNetworking.badLine")]
    private static int BadLine(float delay, float uneven, float loss, float kilobytes)
    {
        GoodLine();
        int count = 0;
        foreach (ZNetPeer peer in ZNet.instance.GetPeers())
        {
            var line = new SlowSocket(SocketOf(peer.m_rpc), Line(delay, uneven, loss, kilobytes, Seed + count),
                Line(delay, uneven, loss, kilobytes, Seed * 2 + count));
            SocketOf(peer.m_rpc) = line;
            count++;
        }

        ModLog.Info($"WorldTestHooks.BadLine: {count} connection(s), {delay}ms, +{uneven}ms, {loss}%, {kilobytes} " +
                    $"KB/s");
        return count;
    }

    /// Every connection is as it was. What still waited on a bad line is lost, so do it before somebody leaves.
    [TestHook("KyPerformanceAndNetworking.goodLine")]
    private static int GoodLine()
    {
        int count = 0;
        foreach (ZNetPeer peer in ZNet.instance.GetPeers().Where(one => SocketOf(one.m_rpc) is SlowSocket))
        {
            SocketOf(peer.m_rpc) = ((SlowSocket)SocketOf(peer.m_rpc)).Real;
            count++;
        }

        ModLog.Info($"WorldTestHooks.GoodLine: {count} connection(s)");
        return count;
    }

    /// Remembers every saved thing of the world under this name. Returns how many.
    [TestHook("KyPerformanceAndNetworking.worldNote")]
    private static int WorldNote(string name)
    {
        var note = new Dictionary<ZDOID, (string Content, int Kind)>();
        foreach (KeyValuePair<ZDOID, ZDO> one in Records(ZDOMan.instance).Where(one => one.Value.Persistent))
        {
            var package = new ZPackage();
            one.Value.Serialize(package);
            var key = new ContentKey();
            foreach (byte part in package.GetArray())
            {
                key.Add(part);
            }

            note[one.Key] = (key.ToString(), one.Value.GetPrefab());
        }

        Notes[name] = note;
        ModLog.Info($"WorldTestHooks.WorldNote: {name}, {note.Count} thing(s)");
        return note.Count;
    }

    /// Compares two notes. Returns "missing=0, new=0, other=0"; the kinds that differ are in a file of the cache
    /// folder.
    [TestHook("KyPerformanceAndNetworking.worldCompare")]
    private static string WorldCompare(string before, string after)
    {
        Dictionary<ZDOID, (string Content, int Kind)> one = Notes[before], two = Notes[after];
        IEnumerable<(string, int Kind)> missing = one.Where(thing => !two.ContainsKey(thing.Key))
            .Select(thing => ("missing", thing.Value.Kind));
        IEnumerable<(string, int Kind)> added = two.Where(thing => !one.ContainsKey(thing.Key))
            .Select(thing => ("new", thing.Value.Kind));
        IEnumerable<(string, int Kind)> other = one.Where(thing =>
            two.TryGetValue(thing.Key, out (string Content, int Kind) now) &&
            now.Content != thing.Value.Content).Select(thing => ("other", thing.Value.Kind));
        List<(string What, int Kind)> all = missing.Concat(added).Concat(other).ToList();
        string folder = Path.Combine(Paths.CachePath, Plugin.ModName);
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "world-compare.csv"), all.GroupBy(thing => thing)
            .OrderByDescending(group => group.Count())
            .Select(group => $"{group.Key.What};{NameOf(group.Key.Kind)};{group.Count()}"));
        string result = $"missing={all.Count(thing => thing.What == "missing")}, " +
                        $"new={all.Count(thing => thing.What == "new")}, " +
                        $"other={all.Count(thing => thing.What == "other")}";
        ModLog.Info($"WorldTestHooks.WorldCompare: {before} and {after}: {result}");
        return result;
    }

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

        ModLog.Info($"WorldTestHooks.BorderStep: {highest:0.0000}m between {tiles.Count} tile(s)");
        return Mathf.RoundToInt(highest * Units.MsPerSecond);
    }

    private static LineModel Line(float delay, float uneven, float loss, float kilobytes, int seed)
    {
        ModLog.Verbose($"WorldTestHooks.Line: {delay}ms, seed {seed}");
        return new LineModel(delay, uneven, loss, kilobytes * Units.BytesPerKilobyte, seed);
    }

    private static string NameOf(int kind)
    {
        GameObject prefab = ZNetScene.instance.GetPrefab(kind);
        ModLog.Verbose($"WorldTestHooks.NameOf: {kind}, known={prefab != null}");
        return prefab == null ? kind.ToString() : prefab.name;
    }
}
