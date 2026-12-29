// SentGround.cs - A server builds the ground ahead of a traveller and sends it (STR-13). A trial.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     A server builds the ground ahead of a traveller and sends it (STR-13). A trial: it saves work on the PC of the
///     player and costs traffic. The player compares some points of the first twelve tiles with his own calculation;
///     after any difference he takes nothing more from this server.
/// </summary>
internal static class SentGround
{
    internal const string Ability = "ground-1";
    private const float LookSeconds = 0.5f;
    private const int Compared = 12;
    private const int Points = 25;
    private const int MostSent = 400;
    private const int ColorParts = 4;

    private static readonly AccessTools.FieldRef<HeightmapBuilder, object> Lock =
        AccessTools.FieldRefAccess<HeightmapBuilder, object>("m_lock");

    private static readonly AccessTools.FieldRef<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>> Ready =
        AccessTools.FieldRefAccess<HeightmapBuilder, List<HeightmapBuilder.HMBuildData>>("m_ready");

    private static readonly Action<HeightmapBuilder, HeightmapBuilder.HMBuildData> Build =
        AccessTools.MethodDelegate<Action<HeightmapBuilder, HeightmapBuilder.HMBuildData>>(
            AccessTools.Method(typeof(HeightmapBuilder), "Build"));

    private static readonly Dictionary<long, (Vector3 Place, float At)> Seen = new();
    private static readonly Dictionary<long, HashSet<(int, int)>> Sent = new();
    private static readonly Queue<(long To, HeightmapBuilder.HMBuildData Tile)> Built = new();
    private static float _next;
    private static int _compared;
    private static bool _trusts = true;

    /// <summary>On the server: who travels, and what does he need next?</summary>
    internal static void Round(float now)
    {
        bool server = ZNet.instance != null && ZNet.instance.IsServer() && ZoneSystem.instance != null;
        if (server && now >= _next)
        {
            _next = now + LookSeconds;
            foreach (ZNetPeer peer in ZNet.instance.GetPeers().Where(one => one.IsReady() && Talk.Has(one, Ability)))
            {
                Look(peer, now);
            }
        }

        Send();
        if (RuleLog.Due("SentGround.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SentGround.Round", RuleLog.DetailSeconds,
                $"SentGround.Round: server={server}, {Sent.Values.Sum(one => one.Count)} tile(s) sent, " +
                $"trusts={_trusts}");
        }
    }

    /// <summary>On the PC of a player: a tile came.</summary>
    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        var tile = new HeightmapBuilder.HMBuildData(package.ReadVector3(), package.ReadInt(), package.ReadSingle(),
            false,
            WorldGenerator.instance);
        float[] numbers = Numbers(Utils.Decompress(package.ReadByteArray()));
        int points = (tile.m_width + 1) * (tile.m_width + 1);
        bool fits = _trusts && numbers.Length == points * (1 + ColorParts);
        if (fits)
        {
            Fill(tile, numbers, points);
            fits = _compared >= Compared || IsRight(tile);
            _compared++;
            _trusts = fits;
        }

        if (fits)
        {
            HeightmapBuilder builder = HeightmapBuilder.instance;
            lock (Lock(builder))
            {
                Ready(builder).Add(tile);
            }
        }

        SentGroundFeature.Ground.Counter.Count(fits);
        ModLog.Verbose($"SentGround.Take: {tile.m_center} from {peer.m_playerName}, takes={fits}");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SentGround.Forget: {_compared} compared, trusts={_trusts}");
        Seen.Clear();
        Sent.Clear();
        lock (Built)
        {
            Built.Clear();
        }

        (_compared, _trusts, _next) = (0, true, 0f);
    }

    private static void Look(ZNetPeer peer, float now)
    {
        Vector3 place = peer.m_refPos;
        bool known = Seen.TryGetValue(peer.m_uid, out (Vector3 Place, float At) last) && now > last.At;
        Vector3 speed = known ? (place - last.Place) / (now - last.At) : Vector3.zero;
        Seen[peer.m_uid] = (place, now);
        if (!Sent.TryGetValue(peer.m_uid, out HashSet<(int, int)> sent) || sent.Count > MostSent)
        {
            Sent[peer.m_uid] = sent = new HashSet<(int, int)>();
        }

        Vector2s zone = ZoneSystem.GetZone(place);
        Heightmap like = ZoneSystem.instance.m_zonePrefab.GetComponentInChildren<Heightmap>();
        int reach = ZNet.instance.GetSyncedSimulationDistance().NearSimulationDistance;
        List<(int X, int Y)> tiles = TilesAhead.Of(zone.x, zone.y, reach, speed.x, speed.z);
        foreach ((int X, int Y) one in tiles.Where(sent.Add))
        {
            var tile = new HeightmapBuilder.HMBuildData(ZoneSystem.GetZonePos(new Vector2s(one.X, one.Y)), like.m_width,
                like.m_scale, false, WorldGenerator.instance);
            HeightmapBuilder builder = HeightmapBuilder.instance;
            long to = peer.m_uid;
            Workers.All.Run(() => Make(builder, tile, to));
        }

        RuleLog.Decision("SentGround.Look", tiles.Count);
    }

    // on another core, with the calculation of the game
    private static void Make(HeightmapBuilder builder, HeightmapBuilder.HMBuildData tile, long to)
    {
        Build(builder, tile);
        lock (Built)
        {
            Built.Enqueue((to, tile));
        }

        if (RuleLog.Take("SentGround.Make", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"SentGround.Make: {tile.m_center}");
        }
    }

    // one in a frame
    private static void Send()
    {
        (long To, HeightmapBuilder.HMBuildData Tile) one = default;
        lock (Built)
        {
            if (Built.Count > 0)
            {
                one = Built.Dequeue();
            }
        }

        ZNetPeer peer = one.Tile == null || ZNet.instance == null ? null : ZNet.instance.GetPeer(one.To);
        if (peer != null)
        {
            byte[] packed = Utils.Compress(Bytes(one.Tile));
            Talk.Send(peer, Ability, package =>
            {
                package.Write(one.Tile.m_center);
                package.Write(one.Tile.m_width);
                package.Write(one.Tile.m_scale);
                package.Write(packed);
            });
            RuleLog.Verbose($"SentGround.Send: {one.Tile.m_center}, {packed.Length} bytes");
        }

        RuleLog.Decision("SentGround.Send", peer != null);
    }

    private static byte[] Bytes(HeightmapBuilder.HMBuildData tile)
    {
        float[] numbers = tile.m_baseHeights
            .Concat(tile.m_baseMask.SelectMany(one => new[] { one.r, one.g, one.b, one.a })).ToArray();
        byte[] bytes = new byte[numbers.Length * sizeof(float)];
        Buffer.BlockCopy(numbers, 0, bytes, 0, bytes.Length);
        return RuleLog.Decision("SentGround.Bytes", bytes);
    }

    private static float[] Numbers(byte[] bytes)
    {
        float[] numbers = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, numbers, 0, numbers.Length * sizeof(float));
        return RuleLog.Decision("SentGround.Numbers", numbers);
    }

    private static void Fill(HeightmapBuilder.HMBuildData tile, float[] numbers, int points)
    {
        tile.m_baseHeights = numbers.Take(points).ToList();
        tile.m_baseMask = Enumerable.Range(0, points).Select(i => points + i * ColorParts)
            .Select(at => ColorAt(numbers, at)).ToArray();
        float side = tile.m_width * tile.m_scale;
        Vector3 corner = tile.m_center - new Vector3(side / 2f, 0f, side / 2f);
        WorldGenerator land = tile.m_worldGen;
        tile.m_cornerBiomes = new[]
        {
            land.GetBiomeSector(corner.x, corner.z), land.GetBiomeSector(corner.x + side, corner.z),
            land.GetBiomeSector(corner.x, corner.z + side), land.GetBiomeSector(corner.x + side, corner.z + side)
        };
        RuleLog.Decision("SentGround.Fill", points);
    }

    private static Color ColorAt(float[] numbers, int at)
    {
        const int blue = 2, clear = 3;
        return new Color(numbers[at], numbers[at + 1], numbers[at + blue], numbers[at + clear]);
    }

    // only where all corners have one biome the height of a point is one formula; other tiles are believed after these
    private static bool IsRight(HeightmapBuilder.HMBuildData tile)
    {
        float side = tile.m_width * tile.m_scale;
        Vector3 corner = tile.m_center - new Vector3(side / 2f, 0f, side / 2f);
        WorldGenerator land = tile.m_worldGen;
        Heightmap.Biome biome = land.GetBiome(corner.x, corner.z);
        bool one = land.GetBiome(corner.x + side, corner.z) == biome &&
                   land.GetBiome(corner.x, corner.z + side) == biome &&
                   land.GetBiome(corner.x + side, corner.z + side) == biome;
        int step = Math.Max(1, tile.m_baseHeights.Count / Points);
        bool right = !one || Enumerable.Range(0, Points).All(i => IsSame(tile, corner, biome, i * step));
        return RuleLog.Decision("SentGround.IsRight", right);
    }

    private static bool IsSame(HeightmapBuilder.HMBuildData tile, Vector3 corner, Heightmap.Biome biome, int i)
    {
        float east = (float)(corner.x + (double)(i % (tile.m_width + 1)) * tile.m_scale);
        float north = (float)(corner.z + (double)(i / (tile.m_width + 1)) * tile.m_scale);
        float height = tile.m_worldGen.GetBiomeHeight(biome, east, north, out _);
        return RuleLog.Decision("SentGround.IsSame", Exactly.Same(height, tile.m_baseHeights[i]));
    }
}
