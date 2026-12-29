// CopyDraw.cs - Draws the same model at many places with as few orders as the material allows (CRW-13).

using System.Collections.Generic;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>Draws the same model at many places with as few orders as the material allows (CRW-13).</summary>
internal sealed class CopyDraw
{
    private const float Everywhere = 100000f;
    private const int MostInOneOrder = 511;

    private readonly Dictionary<(Mesh, int, Material), (FigureLook.Part Like, List<Matrix4x4> Places)> _groups = new();

    // lists of the frame before, so a crowd makes no garbage
    private readonly Stack<List<Matrix4x4>> _spare = new();

    internal void Add(PoseSet.Part[] pose, FigureLook look, Matrix4x4 at)
    {
        int count = Mathf.Min(pose.Length, look.Parts.Length);
        for (int i = 0; i < count; i++)
        {
            FigureLook.Part like = look.Parts[i];
            for (int sub = 0; sub < Mathf.Min(pose[i].Mesh.subMeshCount, like.Materials.Length); sub++)
            {
                if (like.Materials[sub] != null)
                {
                    Place(pose[i].Mesh, sub, like, at * pose[i].At);
                }
            }
        }

        RuleLog.Decision("CopyDraw.Add", count);
    }

    /// <summary>Draws all of them and forgets them. Returns the number of orders.</summary>
    internal int Draw()
    {
        int orders = 0;
        foreach (KeyValuePair<(Mesh Mesh, int Sub, Material Material), (FigureLook.Part Like, List<Matrix4x4> Places)>
                     one in _groups)
        {
            List<Matrix4x4> places = one.Value.Places;
            for (int from = 0; from < places.Count; from += MostInOneOrder)
            {
                Graphics.RenderMeshInstanced(LookOf(one.Key.Material, one.Value.Like), one.Key.Mesh, one.Key.Sub,
                    places,
                    Mathf.Min(MostInOneOrder, places.Count - from), from);
                orders++;
            }

            places.Clear();
            _spare.Push(places);
        }

        _groups.Clear();
        return RuleLog.Decision("CopyDraw.Draw", orders);
    }

    // a figure with colours of its own, or a material that cannot draw copies, is drawn alone
    private void Place(Mesh mesh, int sub, FigureLook.Part like, Matrix4x4 at)
    {
        Material material = like.Materials[sub];
        bool together = material.enableInstancing && like.Values == null;
        if (!together)
        {
            RenderParams look = LookOf(material, like);
            look.matProps = like.Values;
            Graphics.RenderMesh(look, mesh, sub, at);
        }
        else if (_groups.TryGetValue((mesh, sub, material), out (FigureLook.Part Like, List<Matrix4x4> Places) group))
        {
            group.Places.Add(at);
        }
        else
        {
            List<Matrix4x4> places = _spare.Count > 0 ? _spare.Pop() : new List<Matrix4x4>();
            places.Add(at);
            _groups[(mesh, sub, material)] = (like, places);
        }

        RuleLog.Decision("CopyDraw.Place", together);
    }

    private static RenderParams LookOf(Material material, FigureLook.Part like)
    {
        return RuleLog.Decision("CopyDraw.LookOf", new RenderParams(material)
        {
            layer = like.Layer,
            shadowCastingMode = like.Shadows,
            receiveShadows = like.Receives,
            worldBounds = new Bounds(Vector3.zero, Vector3.one * Everywhere)
        });
    }
}
