// DistantGround.cs - The far land is prepared piece by piece and shown in one frame (STR-10).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The far land is prepared piece by piece and shown in one frame (STR-10). Every 256 m the game makes all nine
///     pieces of it in one frame. Here one piece is made in each frame while the old land stays, then all are swapped.
///     Same points, colours and light as in the game.
/// </summary>
internal static class DistantGround
{
    private const int RedBits = 24;
    private const int GreenBits = 16;
    private const int BlueBits = 8;
    private static readonly Type Region = AccessTools.Inner(typeof(TerrainLod), "HeightmapWithOffset");

    private static readonly AccessTools.FieldRef<object, Heightmap> Ground =
        AccessTools.FieldRefAccess<Heightmap>(Region, "m_heightmap");

    private static readonly AccessTools.FieldRef<object, Vector3> Offset =
        AccessTools.FieldRefAccess<Vector3>(Region, "m_offset");

    private static readonly AccessTools.FieldRef<Heightmap, Mesh> Picture =
        AccessTools.FieldRefAccess<Heightmap, Mesh>("m_renderMesh");

    private static readonly AccessTools.FieldRef<Heightmap, MeshFilter> Shown =
        AccessTools.FieldRefAccess<Heightmap, MeshFilter>("m_meshFilter");

    private static readonly AccessTools.FieldRef<Heightmap, List<float>> Heights =
        AccessTools.FieldRefAccess<Heightmap, List<float>>("m_heights");

    private static readonly Dictionary<Heightmap, (Vector3 Place, Mesh Mesh, List<float> Heights)> Ready = new();

    /// <summary>Expected outcome: true when every piece is prepared, so all may be shown in this frame.</summary>
    internal static bool IsPrepared(IList regions, Vector3 center)
    {
        bool prepared = SpareTime.Loading;
        if (!prepared)
        {
            object next = regions.Cast<object>()
                .FirstOrDefault(region => !Has(Ground(region), center + Offset(region)));
            prepared = next == null;
            if (next != null)
            {
                Prepare(Ground(next), center + Offset(next));
            }
        }

        ModLog.Verbose($"DistantGround.IsPrepared: {Ready.Count} of {regions.Count}, returns {prepared}");
        return prepared;
    }

    private static void Show(Heightmap ground, Mesh mesh)
    {
        Mesh old = Picture(ground);
        Picture(ground) = mesh;
        Shown(ground).mesh = mesh;
        Ready.Remove(ground);
        if (old != null)
        {
            Object.Destroy(old);
        }

        ModLog.Verbose($"DistantGround.Show: the piece at {ground.transform.position}");

        if (RuleLog.Due("DistantGround.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DistantGround.Show", RuleLog.DetailSeconds, $"DistantGround.Show: {mesh.vertexCount} " +
                                                                       $"point(s), {Ready.Count} left");
        }
    }

    /// <summary>Expected outcome: true when the prepared picture is shown; false leaves it to the game.</summary>
    internal static bool TryShow(Heightmap ground)
    {
        bool known = Ready.TryGetValue(ground, out (Vector3 Place, Mesh Mesh, List<float> Heights) ready);
        bool fits = known && ready.Mesh != null && ready.Place == ground.transform.position &&
                    ready.Heights.SequenceEqual(Heights(ground));
        bool show = fits && !CheckMode.On;
        if (known && !show)
        {
            List<float> now = Heights(ground);
            float worst = ready.Heights == null
                ? -1f
                : ready.Heights.Zip(now, (one, other) => Mathf.Abs(one - other)).DefaultIfEmpty(-1f).Max();
            ModLog.Verbose($"DistantGround.TryShow: left to the game, fits={fits}, mesh={ready.Mesh != null}, at " +
                           $"{ground.transform.position}, prepared at {ready.Place}, {now.Count} height(s) against " +
                           $"{ready.Heights?.Count ?? 0}, worst difference {worst:0.000}");
        }

        if (show)
        {
            Show(ground, ready.Mesh);
        }
        else if (known && !fits)
        {
            // something near changed the land in between, or it was not prepared
            Ready.Remove(ground);
            Object.Destroy(ready.Mesh);
        }
        else
        {
            // not far land, or the check compares it afterwards
        }

        if (known)
        {
            ZoneUnits.FarLand.Counter.Count(show);
        }

        if (RuleLog.Due("DistantGround.TryShow", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DistantGround.TryShow", RuleLog.DetailSeconds, $"DistantGround.TryShow: known={known}, " +
                                                                          $"fits={fits}, returns {show}");
        }

        return show;
    }

    /// <summary>Check mode: the game has drawn it, is ours the same?</summary>
    internal static void Check(Heightmap ground)
    {
        bool known = Ready.TryGetValue(ground, out (Vector3 Place, Mesh Mesh, List<float> Heights) ready) &&
                     ready.Mesh != null;
        if (known)
        {
            Mesh game = Picture(ground);
            bool same = game.vertices.SequenceEqual(ready.Mesh.vertices) &&
                        game.triangles.SequenceEqual(ready.Mesh.triangles) && game.uv.SequenceEqual(ready.Mesh.uv);
            same = same && game.colors32.Select(Number).SequenceEqual(ready.Mesh.colors32.Select(Number)) &&
                   game.normals.SequenceEqual(ready.Mesh.normals);
            ZoneUnits.FarLand.Compare(same, $"far land at {ready.Place}");
            Ready.Remove(ground);
            Object.Destroy(ready.Mesh);
        }

        if (RuleLog.Due("DistantGround.Check", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DistantGround.Check", RuleLog.DetailSeconds, $"DistantGround.Check: known={known}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"DistantGround.Forget: {Ready.Count} prepared");
        foreach ((Vector3 _, Mesh mesh, List<float> _) in Ready.Values)
        {
            Object.Destroy(mesh);
        }

        Ready.Clear();
    }

    private static int Number(Color32 color)
    {
        return RuleLog.Decision("DistantGround.Number",
            (color.r << RedBits) | (color.g << GreenBits) | (color.b << BlueBits) | color.a);
    }

    private static bool Has(Heightmap ground, Vector3 place)
    {
        bool result = Ready.TryGetValue(ground, out (Vector3 Place, Mesh Mesh, List<float> Heights) ready) &&
                      ready.Place == place;
        return RuleLog.Decision("DistantGround.Has", result);
    }

    private static void Prepare(Heightmap ground, Vector3 place)
    {
        if (Ready.TryGetValue(ground, out (Vector3 Place, Mesh Mesh, List<float> Heights) old))
        {
            Object.Destroy(old.Mesh);
        }

        HeightmapBuilder.HMBuildData data = UrgentGround.Look(HeightmapBuilder.instance,
            new HeightmapBuilder.HMBuildData(place, ground.m_width, ground.m_scale, true, WorldGenerator.instance));

        // without the data the game makes this piece itself
        Ready[ground] = (place, data == null ? null : Build(data), data?.m_baseHeights);
        ModLog.Verbose($"DistantGround.Prepare: at {place}, data={data != null}");
    }

    // the same steps as Heightmap.CalcVertex, RebuildCollisionMesh and RebuildRenderMesh of Valheim 1.0.32
    private static Mesh Build(HeightmapBuilder.HMBuildData data)
    {
        int side = data.m_width + 1;
        double scale = data.m_scale;
        float half = (float)(data.m_width * scale * -0.5);
        Vector3 corner = data.m_center + new Vector3(half, 0f, half);
        var points = new List<Vector3>(side * side);
        var colors = new List<Color32>(side * side);
        var texture = new List<Vector2>(side * side);
        for (int z = 0; z < side; z++)
        {
            for (int x = 0; x < side; x++)
            {
                points.Add(new Vector3(half, 0f, half) +
                           new Vector3((float)(x * scale), data.m_baseHeights[z * side + x], (float)(z * scale)));
                colors.Add(Heightmap.GetBiomeColor(data.m_worldGen.GetBiomeSector((float)(corner.x + x * scale),
                    (float)(corner.z + z * scale))));
                texture.Add(new Vector2((float)(x / (double)data.m_width), (float)(z / (double)data.m_width)));
            }
        }

        var mesh = new Mesh { name = "___Heightmap m_renderMesh" };
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetUVs(0, texture);
        mesh.SetIndices(Triangles(data.m_width), MeshTopology.Triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        ModLog.Verbose($"DistantGround.Build: {points.Count} point(s) at {data.m_center}");
        return mesh;
    }

    private static int[] Triangles(int width)
    {
        int[] corners = new int[width * width * 6];
        int next = 0;
        for (int z = 0; z < width; z++)
        {
            for (int x = 0; x < width; x++)
            {
                int here = z * (width + 1) + x;
                int above = here + width + 1;
                foreach (int corner in new[] { here, above, here + 1, here + 1, above, above + 1 })
                {
                    corners[next++] = corner;
                }
            }
        }

        ModLog.Verbose($"DistantGround.Triangles: {corners.Length} corner(s)");
        return corners;
    }
}
