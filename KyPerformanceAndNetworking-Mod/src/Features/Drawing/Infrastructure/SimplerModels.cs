// SimplerModels.cs - Things without a far version get two simpler models (REN-33).

// kydl:read-only-observer - it only asks which things are creatures, to leave them alone.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Things without a far version get two simpler models (REN-33). Building pieces, creatures and items are left
///     alone. At most one new model is made in a frame.
/// </summary>
internal static class SimplerModels
{
    private const int LeastCorners = 4500;
    private const int LooksPerFrame = 200;
    private const float RoundSeconds = 3f;
    private const float FirstCells = 24f;
    private const float SecondCells = 10f;
    private const float UseFirst = 0.15f;
    private const float UseSecond = 0.05f;

    private const string FarName = "KyPAN far";

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Things =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly Dictionary<Mesh, Mesh[]> Models = new();
    private static readonly HashSet<ZNetView> Looked = new();
    private static readonly List<LODGroup> Ours = new();
    private static readonly Queue<ZNetView> Waiting = new();
    private static float _next;

    internal static void Round(float now)
    {
        bool works = ZNetScene.instance != null && !SpareTime.Loading;
        if (works && now >= _next && Waiting.Count == 0)
        {
            _next = now + RoundSeconds;
            LookAround();
        }

        SimplerModelsFeature.Far.Counter.Count(works && MakeOne());
        if (RuleLog.Due("SimplerModels.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SimplerModels.Round", RuleLog.DetailSeconds,
                $"SimplerModels.Round: {Ours.Count} thing(s), {Models.Count} model(s), {Waiting.Count} wait");
        }
    }

    private static void LookAround()
    {
        Looked.RemoveWhere(one => one == null);
        Ours.RemoveAll(one => one == null);
        foreach (ZNetView one in Things(ZNetScene.instance).Values.Where(one => one != null && Looked.Add(one)))
        {
            Waiting.Enqueue(one);
        }

        RuleLog.Decision("SimplerModels.LookAround", Waiting.Count);
    }

    private static bool MakeOne()
    {
        bool made = false;
        for (int i = 0; i < LooksPerFrame && !made && Waiting.Count > 0; i++)
        {
            ZNetView one = Waiting.Dequeue();
            made = one != null && Fits(one) && Give(one);
        }

        return RuleLog.Decision("SimplerModels.MakeOne", made);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SimplerModels.Forget: {Ours.Count} thing(s) as in the game");
        foreach (LODGroup one in Ours.Where(one => one != null))
        {
            foreach (Renderer far in one.GetLODs().Skip(1).SelectMany(step => step.renderers)
                         .Where(far => far != null && far.name == FarName).Distinct())
            {
                Object.Destroy(far.gameObject);
            }

            Object.Destroy(one);
        }

        foreach (Mesh one in Models.Values.SelectMany(one => one).Where(one => one != null))
        {
            Object.Destroy(one);
        }

        Ours.Clear();
        Models.Clear();
        Looked.Clear();
        Waiting.Clear();
        _next = 0f;
    }

    private static bool Fits(ZNetView one)
    {
        bool other = one.GetComponent<WearNTear>() != null || one.GetComponent<Character>() != null ||
                     one.GetComponent<ItemDrop>() != null || one.GetComponentInChildren<LODGroup>(true) != null;
        return RuleLog.Decision("SimplerModels.Fits", !other);
    }

    private static bool Give(ZNetView one)
    {
        MeshRenderer[] all = one.GetComponentsInChildren<MeshRenderer>();
        var heavy = all.Where(model => IsHeavy(model)).ToList();
        if (heavy.Count > 0)
        {
            Renderer[] light = all.Except(heavy).ToArray<Renderer>();
            LODGroup steps = one.gameObject.AddComponent<LODGroup>();
            steps.SetLODs(new[]
            {
                new LOD(UseFirst, all.ToArray<Renderer>()),
                new LOD(UseSecond, light.Concat(heavy.Select(model => Far(model, 0))).ToArray()),
                new LOD(0f, light.Concat(heavy.Select(model => Far(model, 1))).ToArray())
            });
            steps.RecalculateBounds();
            Ours.Add(steps);
        }

        return RuleLog.Decision("SimplerModels.Give", heavy.Count > 0);
    }

    private static bool IsHeavy(MeshRenderer model)
    {
        Mesh mesh = model.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        return RuleLog.Decision("SimplerModels.IsHeavy",
            mesh != null && mesh.subMeshCount == 1 && mesh.GetIndexCount(0) >= LeastCorners &&
            ReadableMeshes.Of(mesh) != null);
    }

    private static Renderer Far(MeshRenderer model, int step)
    {
        Mesh mesh = model.GetComponent<MeshFilter>().sharedMesh;
        if (!Models.TryGetValue(mesh, out Mesh[] simpler))
        {
            Models[mesh] = simpler = new[] { Simpler(mesh, FirstCells), Simpler(mesh, SecondCells) };
        }

        var far = new GameObject(FarName) { layer = model.gameObject.layer };
        far.transform.SetParent(model.transform, false);
        far.AddComponent<MeshFilter>().sharedMesh = simpler[step];
        MeshRenderer picture = far.AddComponent<MeshRenderer>();
        picture.sharedMaterials = model.sharedMaterials;
        picture.shadowCastingMode = model.shadowCastingMode;
        RuleLog.Decision("SimplerModels.Far", step);
        return picture;
    }

    private static Mesh Simpler(Mesh mesh, float cells)
    {
        Mesh source = ReadableMeshes.Of(mesh);
        Vector3 size = mesh.bounds.size;
        int[] corners = SimplerModel.Of(Flat(source.vertices), Flat(source.normals), source.triangles,
            Mathf.Max(0.001f, Mathf.Max(size.x, size.y, size.z) / cells));
        Mesh simpler = Object.Instantiate(source);
        simpler.name = FarName;
        simpler.triangles = corners;
        simpler.bounds = mesh.bounds;
        ModLog.Verbose($"SimplerModels.Simpler: {mesh.name}, {corners.Length} of {mesh.GetIndexCount(0)} corner(s)");
        return simpler;
    }

    private static float[] Flat(Vector3[] all)
    {
        return RuleLog.Decision("SimplerModels.Flat", all.SelectMany(one => new[] { one.x, one.y, one.z }).ToArray());
    }
}
