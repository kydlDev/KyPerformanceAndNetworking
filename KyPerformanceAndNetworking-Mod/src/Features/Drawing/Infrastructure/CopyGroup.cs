// CopyGroup.cs - Equal parts of one block that are drawn as copies of one model (REN-22).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Equal parts of one block that are drawn as copies of one model (REN-22). The shader is the game's own, and each
///     copy keeps its place, so the tint that stone gets from its place stays as well.
/// </summary>
internal sealed class CopyGroup
{
    private readonly List<PieceParts.Part> _parts = new();
    private RenderParams _look;
    private Matrix4x4[] _places;

    internal Mesh Mesh { get; set; }

    internal int SubMesh { get; set; }

    internal Material Material { get; set; }

    internal int Layer { get; set; }

    internal ShadowCastingMode Shadows { get; set; }

    internal bool Receives { get; set; }

    internal IReadOnlyList<PieceParts.Part> Parts => _parts;

    internal int Count => _places?.Length ?? _parts.Count;

    /// <summary>Where they stand; known after <see cref="Close" />.</summary>
    internal IReadOnlyList<Matrix4x4> Places => _places;

    /// <summary>The space all of them take.</summary>
    internal Bounds Box => _look.worldBounds;

    internal void Add(PieceParts.Part part)
    {
        _parts.Add(part);
        RuleLog.Decision("CopyGroup.Add", _parts.Count);
    }

    /// <summary>All of them are known: from now on only the places are needed.</summary>
    internal void Close()
    {
        _places = new Matrix4x4[_parts.Count];
        Bounds box = default;
        for (int i = 0; i < _places.Length; i++)
        {
            _places[i] = _parts[i].At;
            Bounds one = GeometryUtility.CalculateBounds(Corners(Mesh.bounds), _places[i]);
            if (i == 0)
            {
                box = one;
            }
            else
            {
                box.Encapsulate(one);
            }
        }

        _parts.Clear();
        _look = new RenderParams(Material)
        {
            layer = Layer,
            shadowCastingMode = Shadows,
            receiveShadows = Receives,
            worldBounds = box
        };
        RuleLog.Verbose($"CopyGroup.Close: {_places.Length} copies in {box.size}");
    }

    internal void Draw()
    {
        int drawn = 0;
        while (drawn < _places.Length)
        {
            int now = CopyRules.InOrder(_places.Length, drawn);
            Graphics.RenderMeshInstanced(_look, Mesh, SubMesh, _places, now, drawn);
            drawn += now;
        }

        RuleLog.Decision("CopyGroup.Draw", drawn);
    }

    private static Vector3[] Corners(Bounds box)
    {
        return RuleLog.Decision("CopyGroup.Corners", new[]
        {
            box.min, box.max, new Vector3(box.min.x, box.min.y, box.max.z),
            new Vector3(box.min.x, box.max.y, box.min.z),
            new Vector3(box.max.x, box.min.y, box.min.z), new Vector3(box.min.x, box.max.y, box.max.z),
            new Vector3(box.max.x, box.min.y, box.max.z), new Vector3(box.max.x, box.max.y, box.min.z)
        });
    }
}
