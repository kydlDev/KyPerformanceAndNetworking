// KeptMaps.cs - The picture of a world map stays on the disk for the next visit (C09).

using System;
using System.Globalization;
using System.IO;
using BepInEx;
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
    private static DiskStore _store;

    internal static void Begin()
    {
        _store = new DiskStore(Path.Combine(Paths.CachePath, Plugin.ModName, "maps"), Most);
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
            mask[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
            points[i] = new Color32(all[at + 4], all[at + 5], all[at + 6], all[at + 7]);
            height[i] = BitConverter.ToSingle(all, at + ColorBytes * 2);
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
                (all[at], all[at + 1], all[at + 2], all[at + 3]) = (mask[i].r, mask[i].g, mask[i].b, mask[i].a);
                (all[at + 4], all[at + 5], all[at + 6], all[at + 7]) =
                    (points[i].r, points[i].g, points[i].b, points[i].a);
                Array.Copy(heights, i * sizeof(float), all, at + ColorBytes * 2, sizeof(float));
            }

            _store.Write(NameOf(map), all);
        }

        RuleLog.Decision("KeptMaps.Write", _store != null);
    }

    private static string NameOf(Minimap map)
    {
        World world = ZNet.World;
        return RuleLog.Decision("KeptMaps.NameOf", string.Join("-", world.m_seed.ToString(CultureInfo.InvariantCulture),
            world.m_worldGenVersion, map.m_textureSize,
            ((int)(map.m_pixelSize * 100f)).ToString(CultureInfo.InvariantCulture),
            Application.version.Replace('.', '_')));
    }
}
