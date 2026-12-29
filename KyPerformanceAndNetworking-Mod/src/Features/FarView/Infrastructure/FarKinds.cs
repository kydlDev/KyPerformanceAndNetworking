// FarKinds.cs - How each kind of tree and building piece looks from very far away (REN-18).

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>
///     How each kind of tree and building piece looks from very far away (REN-18): its coarsest model. Small things and
///     materials that cannot draw copies are left out.
/// </summary>
internal static class FarKinds
{
    private const string Together = "INSTANCING_ON";
    private const float LeastMetres = 1.5f;
    private static readonly Dictionary<int, List<Part>> Known = new();
    private static readonly HashSet<Material> Switched = new();

    /// <summary>The models of a kind; empty when it is not seen from afar.</summary>
    internal static List<Part> Of(int prefab)
    {
        if (!Known.TryGetValue(prefab, out List<Part> parts))
        {
            Known[prefab] = parts = Look(ZNetScene.instance.GetPrefab(prefab));
        }

        return RuleLog.Decision("FarKinds.Of", parts);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"FarKinds.Forget: {Known.Count} kind(s)");
        foreach (Material one in Switched.Where(one => one != null))
        {
            one.enableInstancing = false;
        }

        Switched.Clear();
        Known.Clear();
    }

    private static List<Part> Look(GameObject model)
    {
        var parts = new List<Part>();
        if (model != null && (model.GetComponent<TreeBase>() != null || model.GetComponent<WearNTear>() != null))
        {
            LODGroup steps = model.GetComponentInChildren<LODGroup>(true);
            IEnumerable<MeshRenderer> shown = steps != null
                ? steps.GetLODs().Last().renderers.OfType<MeshRenderer>()
                : model.GetComponentsInChildren<MeshRenderer>(false);
            Matrix4x4 toRoot = model.transform.worldToLocalMatrix;
            foreach (MeshRenderer one in shown)
            {
                Add(parts, one, toRoot);
            }
        }

        RuleLog.Verbose($"FarKinds.Look: {(model == null ? "unknown" : model.name)}, {parts.Count} part(s)");
        return parts;
    }

    private static void Add(List<Part> parts, MeshRenderer one, Matrix4x4 toRoot)
    {
        Mesh mesh = one.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        bool large = mesh != null && Vector3.Scale(mesh.bounds.size, one.transform.lossyScale).magnitude >= LeastMetres;
        for (int i = 0; large && i < Mathf.Min(mesh.subMeshCount, one.sharedMaterials.Length); i++)
        {
            Material material = one.sharedMaterials[i];
            if (material != null && Fits(material))
            {
                parts.Add(new Part(mesh, i, material, one.gameObject.layer, toRoot * one.transform.localToWorldMatrix));
            }
        }

        RuleLog.Decision("FarKinds.Add", large);
    }

    private static bool Fits(Material material)
    {
        bool fits = material.enableInstancing || (material.shader.isSupported &&
                                                  material.shader.keywordSpace.keywordNames.Contains(Together));
        if (fits && !material.enableInstancing)
        {
            material.enableInstancing = true;
            Switched.Add(material);
        }

        return RuleLog.Decision("FarKinds.Fits", fits);
    }

    /// <summary>One model of a kind, and where it is on it.</summary>
    internal readonly record struct Part
    {
        internal Part(Mesh mesh, int subMesh, Material material, int layer, Matrix4x4 at)
        {
            Mesh = mesh;
            SubMesh = subMesh;
            Material = material;
            Layer = layer;
            At = at;
            RuleLog.Decision("FarKinds.Part", at);
        }

        internal Mesh Mesh { get; }

        internal int SubMesh { get; }

        internal Material Material { get; }

        internal int Layer { get; }

        internal Matrix4x4 At { get; }
    }
}
