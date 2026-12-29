// KeptMaps.cs - The picture of a world map stays on the disk for the next visit (C09).

using System;
using System.Globalization;
using System.IO;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Execution;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The picture of a world map stays on the disk for the next visit (C09). It is asked for by all that decides how a
///     world looks, and some hundred points are calculated again before it is believed.
/// </summary>
internal static class KeptMaps
{
    private const long Most = 512L * 1024L * 1024L;
    private const int PointBytes = 12;
    private const int ColorBytes = 4;
    private const int Green = 1;
    private const int Blue = 2;
    private const int Clear = 3;
    private const int HeightAt = 2 * ColorBytes;
    private const float Hundredths = 100f;
    private static DiskStore _store;

    internal static void Begin()
    {
        _store = new DiskStore(Path.Combine(Paths.CachePath, Plugin.ModName, "maps"), Most,
            () => KyClock.UtcNow.UtcDateTime);
        RuleLog.Verbose($"KeptMaps.Begin: {_store}");
    }

    internal static void End()
    {
        RuleLog.Verbose($"KeptMaps.End: {_store}");
        _store?.Dispose();
        _store = null;
    }

    /// <summary>Expected outcome: false when there is none for this world.</summary>
    internal static bool TryRead(Minimap map, Color32[] mask, Color32[] points, float[] height)
    {
        byte[] all = _store?.Read(NameOf(map));
        bool fits = all != null && all.Length == mask.Length * PointBytes;
        for (int i = 0; fits && i < mask.Length; i++)
        {
            int at = i * PointBytes;
            mask[i] = ColorAt(all, at);
            points[i] = ColorAt(all, at + ColorBytes);
            height[i] = BitConverter.ToSingle(all, at + HeightAt);
        }

        return RuleLog.Decision("KeptMaps.TryRead", fits);
    }

    internal static void Write(Minimap map, Color32[] mask, Color32[] points, float[] height)
    {
        if (_store != null)
        {
            byte[] all = new byte[mask.Length * PointBytes];
            byte[] heights = new byte[height.Length * sizeof(float)];
            Buffer.BlockCopy(height, 0, heights, 0, heights.Length);
            for (int i = 0; i < mask.Length; i++)
            {
                int at = i * PointBytes;
                Put(all, at, mask[i]);
                Put(all, at + ColorBytes, points[i]);
                Array.Copy(heights, i * sizeof(float), all, at + HeightAt, sizeof(float));
            }

            _store.Write(NameOf(map), all);
        }

        RuleLog.Decision("KeptMaps.Write", _store != null);
    }

    private static Color32 ColorAt(byte[] all, int at)
    {
        return new Color32(all[at], all[at + Green], all[at + Blue], all[at + Clear]);
    }

    private static void Put(byte[] all, int at, Color32 color)
    {
        (all[at], all[at + Green]) = (color.r, color.g);
        (all[at + Blue], all[at + Clear]) = (color.b, color.a);
    }

    private static string NameOf(Minimap map)
    {
        World world = ZNet.World;
        return RuleLog.Decision("KeptMaps.NameOf", string.Join("-", world.m_seed.ToString(CultureInfo.InvariantCulture),
            world.m_worldGenVersion, map.m_textureSize,
            ((int)(map.m_pixelSize * Hundredths)).ToString(CultureInfo.InvariantCulture),
            Application.version.Replace('.', '_')));
    }
}
