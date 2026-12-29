// WorldMapPicture.cs - The picture of the world map is calculated on several cores (STR-20).

using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The picture of the world map is calculated on several cores (STR-20). The game does it for a new world, and for
///     an older world at every start, one point after the other. The same formulas are used; some hundred points are
///     calculated again one by one, and with any difference the game does all of it itself.
/// </summary>
internal static class WorldMapPicture
{
    private const int Samples = 500;

    private static readonly Func<Minimap, Heightmap.Biome, Color> PointColor =
        AccessTools.MethodDelegate<Func<Minimap, Heightmap.Biome, Color>>(AccessTools.Method(typeof(Minimap),
            "GetPixelColor"));

    private static readonly Func<Minimap, float, float, float, Heightmap.Biome, Color> MaskColor =
        AccessTools.MethodDelegate<Func<Minimap, float, float, float, Heightmap.Biome, Color>>(
            AccessTools.Method(typeof(Minimap), "GetMaskColor"));

    private static readonly Action<Minimap, Color32[], Color32[], float[]> Store =
        AccessTools.MethodDelegate<Action<Minimap, Color32[], Color32[], float[]>>(
            AccessTools.Method(typeof(Minimap), "SaveMapTextureDataToDisk"));

    private static readonly MethodBase[] Formulas =
    {
        AccessTools.Method(typeof(Minimap), "GetPixelColor"), AccessTools.Method(typeof(Minimap), "GetMaskColor")
    };

    /// <summary>Expected outcome: true when the picture is done; false leaves it to the game.</summary>
    private static bool Calculates(Minimap map, WorldGenerator land, Color32[] mask, Color32[] points, float[] height)
    {
        int size = map.m_textureSize;
        Parallel.For(0, size, LandFormulas.Cores, row =>
        {
            for (int i = row * size; i < (row + 1) * size; i++)
            {
                (mask[i], points[i], height[i]) = Point(map, land, i);
            }
        });
        return RuleLog.Decision("WorldMapPicture.Calculates", Proves(map, land, mask, points, height));
    }

    internal static bool TryMake(Minimap map, Texture2D forest, Texture2D colors, Texture2D heights)
    {
        // another mod that changes the land may not expect to be asked by several cores at once
        string rival = LandFormulas.Rival() ??
                       Formulas.Select(LandFormulas.Rival).FirstOrDefault(name => name != null);
        bool made = false;
        if (rival == null)
        {
            var clock = Stopwatch.StartNew();
            int size = map.m_textureSize;
            var mask = new Color32[size * size];
            var points = new Color32[size * size];
            float[] height = new float[size * size];
            WorldGenerator land = WorldGenerator.instance;
            bool read = KeptMaps.TryRead(map, mask, points, height) && Proves(map, land, mask, points, height);
            made = read || Calculates(map, land, mask, points, height);
            if (made)
            {
                Show(map, forest, colors, heights, (mask, points, height));
            }

            if (made && !read)
            {
                KeptMaps.Write(map, mask, points, height);
            }

            ModLog.Info($"The world map was {(read ? "read" : "calculated")} in {clock.Elapsed.TotalSeconds:0.0}s, " +
                        $"right={made}.");
        }

        ArrivalUnits.WorldMap.Counter.Count(made);
        ModLog.Verbose($"WorldMapPicture.TryMake: changed by {rival ?? "nobody"}, returns {made}");
        return made;
    }

    // four million calls on many threads: these write no log
    private static (Color32 Mask, Color32 Color, float Height) Point(Minimap map, WorldGenerator land, int index)
    {
        return Point(map, land, Metres(map, index % map.m_textureSize), Metres(map, index / map.m_textureSize));
    }

    private static (Color32 Mask, Color32 Color, float Height) Point(Minimap map, WorldGenerator land, float east,
        float north)
    {
        return Point(map, land, east, north, land.GetBiome(east, north));
    }

    private static (Color32 Mask, Color32 Color, float Height) Point(Minimap map, WorldGenerator land, float east,
        float north, Heightmap.Biome biome)
    {
        return Point(map, east, north, biome, land.GetBiomeHeight(biome, east, north, out _));
    }

    private static (Color32 Mask, Color32 Color, float Height) Point(Minimap map, float east, float north,
        Heightmap.Biome biome, float height)
    {
        return (MaskColor(map, east, north, height, biome), PointColor(map, biome), height);
    }

    private static float Metres(Minimap map, int line)
    {
        return (line - map.m_textureSize / Units.Twice) * map.m_pixelSize + map.m_pixelSize * Units.Half;
    }

    // the same points again, by this thread alone
    private static bool Proves(Minimap map, WorldGenerator land, Color32[] mask, Color32[] points, float[] height)
    {
        // all over the picture: the step is no multiple of a row
        int step = Math.Max(1, points.Length / Samples - 1);
        bool proves = Enumerable.Range(0, Samples).Select(i => i * step).Where(i => i < points.Length)
            .All(i => Point(map, land, i).Equals((mask[i], points[i], height[i])));
        ModLog.Verbose($"WorldMapPicture.Proves: {Samples} points, returns {proves}");
        return proves;
    }

    private static void Show(Minimap map, Texture2D forest, Texture2D colors, Texture2D heights,
        (Color32[] Mask, Color32[] Points, float[] Height) picture)
    {
        Minimap.DeleteMapTextureData(ZNet.World.m_name);
        forest.SetPixels32(picture.Mask);
        forest.Apply();
        colors.SetPixels32(picture.Points);
        colors.Apply();
        heights.SetPixels(Array.ConvertAll(picture.Height, one => new Color(one, 0f, 0f, 0f)));
        heights.Apply();
        if (FileHelpers.LocalStorageSupport == LocalStorageSupport.Supported)
        {
            Store(map, picture.Mask, picture.Points, picture.Height);
        }

        ModLog.Verbose($"WorldMapPicture.Show: {picture.Points.Length} points");
    }
}
