// PointSource.cs - The points of one model as plain lists, so another thread can join them (REN-02).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The points of one model as plain lists, so another thread can join them (REN-02). What is not there, or is the
///     same as nothing, is an empty list.
/// </summary>
internal sealed class PointSource
{
    private ContentKey? _key;

    internal Vector3[] Places { get; set; } = Array.Empty<Vector3>();

    internal Vector3[] Normals { get; set; } = Array.Empty<Vector3>();

    internal Vector4[] Sides { get; set; } = Array.Empty<Vector4>();

    internal Color32[] Colors { get; set; } = Array.Empty<Color32>();

    /// <summary>Where on the texture each point lies.</summary>
    internal Vector2[] Looks { get; set; } = Array.Empty<Vector2>();

    /// <summary>The second place on a texture.</summary>
    internal Vector2[] Others { get; set; } = Array.Empty<Vector2>();

    internal int[] Corners { get; set; } = Array.Empty<int>();

    /// <summary>The name of all of its numbers; made when it is asked for the first time.</summary>
    internal ContentKey Key => _key ??= JoinFile.KeyOf(this);

    /// <summary>The same model for its shadow: points that only differ in their texture are one.</summary>
    internal PointSource Shape { get; set; }

    /// <summary>Points at the same place that look the same way are one.</summary>
    internal static PointSource ShapeOf(PointSource source)
    {
        var numbers = new Dictionary<(Vector3, Vector3), int>();
        var points = new List<int>();
        int[] same = new int[source.Places.Length];
        for (int i = 0; i < same.Length; i++)
        {
            (Vector3, Vector3) point = (source.Places[i], source.Normals.Length > 0 ? source.Normals[i] : Vector3.zero);
            if (!numbers.TryGetValue(point, out same[i]))
            {
                numbers[point] = same[i] = points.Count;
                points.Add(i);
            }
        }

        int[] kept = points.ToArray();
        RuleLog.Verbose($"PointSource.ShapeOf: {kept.Length} of {same.Length} point(s)");
        return new PointSource
        {
            Places = Pick(source.Places, kept),
            Normals = Pick(source.Normals, kept),
            Corners = source.Corners.Select(one => same[one]).ToArray()
        };
    }

    /// <summary>Only the points with these numbers.</summary>
    internal static T[] Pick<T>(T[] all, int[] used)
    {
        T[] result = all.Length == 0 ? all : Array.ConvertAll(used, one => all[one]);
        RuleLog.Verbose($"PointSource.Pick: {typeof(T).Name}, returns {result.Length} of {all.Length}");
        return result;
    }
}
