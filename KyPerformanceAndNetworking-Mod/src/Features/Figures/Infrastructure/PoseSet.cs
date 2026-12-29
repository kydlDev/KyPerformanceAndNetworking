// PoseSet.cs - The ready poses of one look: the same kind with the same clothes (CRW-03).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Figures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>
///     The ready poses of one look: the same kind with the same clothes (CRW-03). All figures with this look share
///     them. They are taken from real figures while these are far away and move anyway.
/// </summary>
internal sealed class PoseSet
{
    private readonly Dictionary<(int, int), Part[]> _poses = new();
    private readonly Dictionary<int, float> _seconds = new();

    /// <summary>How many models it holds.</summary>
    internal int Models => _poses.Values.Sum(parts => parts.Count(part => part.IsOurs));

    internal bool Has(int motion, int pose)
    {
        return RuleLog.Decision("PoseSet.Has", _poses.ContainsKey((motion, pose)));
    }

    /// <summary>Are all poses of this movement there?</summary>
    internal bool IsWhole(int motion)
    {
        return RuleLog.Decision("PoseSet.IsWhole",
            Enumerable.Range(0, PoseRules.Poses).All(pose => _poses.ContainsKey((motion, pose))));
    }

    /// <summary>How long the movement takes, in seconds.</summary>
    internal float Seconds(int motion)
    {
        return RuleLog.Decision("PoseSet.Seconds", _seconds.TryGetValue(motion, out float one) ? one : 1f);
    }

    internal Part[] Of(int motion, int pose)
    {
        return RuleLog.Decision("PoseSet.Of", _poses[(motion, pose)]);
    }

    /// <summary>Keeps how the figure stands in this moment.</summary>
    internal void Take(int motion, int pose, float seconds, Transform root, IReadOnlyList<Renderer> models)
    {
        Matrix4x4 toRoot = root.worldToLocalMatrix;
        var parts = new List<Part>();
        foreach (Renderer model in models.Where(one => one != null))
        {
            Mesh mesh = null;
            if (model is SkinnedMeshRenderer skin && skin.sharedMesh != null)
            {
                mesh = new Mesh { name = "KyPAN pose" };
                skin.BakeMesh(mesh, true);
            }
            else if (model.TryGetComponent(out MeshFilter filter))
            {
                mesh = filter.sharedMesh;
            }
            else
            {
                // something without a model, such as a trail
            }

            if (mesh != null)
            {
                parts.Add(new Part(mesh, toRoot * model.transform.localToWorldMatrix, model is SkinnedMeshRenderer));
            }
        }

        _seconds[motion] = seconds;
        _poses[(motion, pose)] = parts.ToArray();
        RuleLog.Verbose($"PoseSet.Take: {motion} {pose}, {parts.Count} part(s)");
    }

    internal void Destroy()
    {
        RuleLog.Verbose($"PoseSet.Destroy: {_poses.Count} pose(s)");
        foreach (Part part in _poses.Values.SelectMany(one => one).Where(one => one.IsOurs))
        {
            Object.Destroy(part.Mesh);
        }

        _poses.Clear();
    }

    /// <summary>One model of a pose, and where it is on the figure.</summary>
    internal readonly record struct Part
    {
        internal Part(Mesh mesh, Matrix4x4 at, bool isOurs)
        {
            Mesh = mesh;
            At = at;
            IsOurs = isOurs;
            RuleLog.Decision("PoseSet.Part", isOurs);
        }

        internal Mesh Mesh { get; }

        internal Matrix4x4 At { get; }

        internal bool IsOurs { get; }
    }
}
