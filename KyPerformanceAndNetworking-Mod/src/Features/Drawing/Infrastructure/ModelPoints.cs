// ModelPoints.cs - Reads the points of the game's models once (REN-02).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Reads the points of the game's models once, so they can be joined by another thread (REN-02).</summary>
internal static class ModelPoints
{
    private const int Usual = 2;
    private static readonly Color32 White = new(255, 255, 255, 255);
    private static readonly Dictionary<(Mesh, int), PointSource> Known = new();

    /// <summary>Expected outcome: the points of this part of the model; null when it cannot be joined.</summary>
    internal static PointSource Of(Mesh mesh, int part)
    {
        if (!Known.TryGetValue((mesh, part), out PointSource result))
        {
            Mesh readable = ReadableMeshes.Of(mesh);
            result = readable != null && IsUsual(readable, part) ? Read(readable, part) : null;
            Known[(mesh, part)] = result;
            ModLog.Verbose($"ModelPoints.Of: {mesh.name} {part}, {result?.Places.Length} point(s), shadow " +
                           $"{result?.Shape.Places.Length}, second texture {result?.Others.Length}");
        }

        if (RuleLog.Due("ModelPoints.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ModelPoints.Of", RuleLog.DetailSeconds, $"ModelPoints.Of: {mesh.name} {part}, returns " +
                                                                   $"{result != null}, {Known.Count} known");
        }

        return result;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ModelPoints.Forget: {Known.Count} model(s)");
        Known.Clear();
    }

    // the building pieces of the game are like that; another one stays single instead of looking wrong
    private static bool IsUsual(Mesh mesh, int part)
    {
        bool result = mesh.GetTopology(part) == MeshTopology.Triangles &&
                      mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0) <= Usual &&
                      mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord1) <= Usual &&
                      !mesh.HasVertexAttribute(VertexAttribute.TexCoord2) &&
                      !mesh.HasVertexAttribute(VertexAttribute.TexCoord3);
        return RuleLog.Decision("ModelPoints.IsUsual", result);
    }

    private static PointSource Read(Mesh mesh, int part)
    {
        int[] corners = mesh.GetIndices(part);
        int[] used = corners.Distinct().OrderBy(one => one).ToArray();
        int[] numbers = new int[mesh.vertexCount];
        for (int i = 0; i < used.Length; i++)
        {
            numbers[used[i]] = i;
        }

        Color32[] colors = PointSource.Pick(mesh.colors32, used);
        Vector2[] others = PointSource.Pick(mesh.uv2, used);
        var source = new PointSource
        {
            Places = PointSource.Pick(mesh.vertices, used),
            Normals = PointSource.Pick(mesh.normals, used),
            Sides = PointSource.Pick(mesh.tangents, used),
            Colors = Array.TrueForAll(colors, one => one.Equals(White)) ? Array.Empty<Color32>() : colors,
            Looks = PointSource.Pick(mesh.uv, used),
            Others = Array.TrueForAll(others, one => one.Equals(Vector2.zero)) ? Array.Empty<Vector2>() : others,
            Corners = corners.Select(one => numbers[one]).ToArray()
        };
        source.Shape = PointSource.ShapeOf(source);
        ModLog.Verbose($"ModelPoints.Read: {mesh.name} {part}, {used.Length} of {mesh.vertexCount} point(s) used");
        return source;
    }
}
