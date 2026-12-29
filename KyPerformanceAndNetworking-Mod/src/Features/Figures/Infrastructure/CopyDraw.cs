// CopyDraw.cs - Draws the same model at many places with as few orders as the material allows (CRW-13).

using System.Collections.Generic;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>Draws the same model at many places with as few orders as the material allows (CRW-13).</summary>
internal sealed class CopyDraw
{
    private const int MostInOneOrder = 511;
    private readonly Dictionary<(Mesh, int, Material), (Renderer Like, List<Matrix4x4> Places)> _groups = new();
    private readonly MaterialPropertyBlock _values = new();

    internal void Add(Mesh mesh, Renderer like, Matrix4x4 at)
    {
        Material[] materials = like.sharedMaterials;
        for (int i = 0; i < Mathf.Min(mesh.subMeshCount, materials.Length); i++)
        {
            if (materials[i] != null)
            {
                Place(mesh, i, materials[i], like, at);
            }
        }

        RuleLog.Decision("CopyDraw.Add", materials.Length);
    }

    /// <summary>Draws all of them and forgets them. Returns the number of orders.</summary>
    internal int Draw()
    {
        int orders = 0;
        foreach (KeyValuePair<(Mesh Mesh, int Sub, Material Material), (Renderer Like, List<Matrix4x4> Places)> one in
                 _groups)
        {
            for (int from = 0; from < one.Value.Places.Count; from += MostInOneOrder)
            {
                int count = Mathf.Min(MostInOneOrder, one.Value.Places.Count - from);
                Graphics.RenderMeshInstanced(LookOf(one.Key.Material, one.Value.Like), one.Key.Mesh, one.Key.Sub,
                    one.Value.Places, count, from);
                orders++;
            }
        }

        _groups.Clear();
        return RuleLog.Decision("CopyDraw.Draw", orders);
    }

    // a figure with colours of its own, or a material that cannot draw copies, is drawn alone
    private void Place(Mesh mesh, int sub, Material material, Renderer like, Matrix4x4 at)
    {
        bool together = material.enableInstancing && !like.HasPropertyBlock();
        if (!together)
        {
            RenderParams look = LookOf(material, like);
            if (like.HasPropertyBlock())
            {
                like.GetPropertyBlock(_values);
                look.matProps = _values;
            }

            Graphics.RenderMesh(look, mesh, sub, at);
        }
        else if (_groups.TryGetValue((mesh, sub, material), out (Renderer Like, List<Matrix4x4> Places) group))
        {
            group.Places.Add(at);
        }
        else
        {
            _groups[(mesh, sub, material)] = (like, new List<Matrix4x4> { at });
        }

        RuleLog.Decision("CopyDraw.Place", together);
    }

    private static RenderParams LookOf(Material material, Renderer like)
    {
        return RuleLog.Decision("CopyDraw.LookOf", new RenderParams(material)
        {
            layer = like.gameObject.layer,
            shadowCastingMode = like.shadowCastingMode,
            receiveShadows = like.receiveShadows,
            worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f)
        });
    }
}
