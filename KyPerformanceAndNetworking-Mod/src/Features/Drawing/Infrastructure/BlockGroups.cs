// BlockGroups.cs - The parts of one block, sorted by what can be drawn in one go (REN-02).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The parts of one block, sorted by what can be drawn in one go (REN-02).</summary>
internal sealed class BlockGroups
{
    private readonly Dictionary<(Material, int, ShadowCastingMode, bool), JoinGroup> _groups = new();
    private JoinGroup _shadow;

    /// <summary>One shadow for all solid materials of a block, unless a test wants the old way.</summary>
    internal static bool OneShadow { get; set; } = true;

    internal int Count => _groups.Count;

    /// <summary>All of them, the common shadow last.</summary>
    internal List<JoinGroup> All()
    {
        var all = _groups.Values.ToList();
        if (_shadow != null)
        {
            all.Add(_shadow);
        }

        ModLog.Verbose($"BlockGroups.All: returns {all.Count} group(s), shadow={_shadow != null}");
        return all;
    }

    /// <summary>All materials of a part.</summary>
    internal void Add(PieceParts.Part part, Matrix4x4 at)
    {
        int count = CountOf(part);
        for (int i = 0; i < count; i++)
        {
            Add(part, i, at);
        }

        if (RuleLog.Due("BlockGroups.Add.All", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockGroups.Add.All", RuleLog.DetailSeconds, $"BlockGroups.Add: {count} material(s)");
        }
    }

    /// <summary>Can its corners be read? If not, the whole piece stays with the game.</summary>
    internal static bool HasPoints(PieceParts.Part part)
    {
        bool result = true;
        for (int i = 0; result && i < Mathf.Min(part.Mesh.subMeshCount, part.Materials.Length); i++)
        {
            result = ModelPoints.Of(part.Mesh, i) != null;
        }

        return RuleLog.Decision("BlockGroups.HasPoints", result);
    }

    private void Add(PieceParts.Part part, int i, Matrix4x4 at)
    {
        Material material = part.Materials[i];
        PointSource points = ModelPoints.Of(part.Mesh, i);
        MeshRenderer like = part.Kind != null ? part.Kind : part.Renderer;
        ShadowCastingMode shadows = like.shadowCastingMode;
        int layer = like.gameObject.layer;
        bool castsWithOthers = CastsWithOthers(shadows, material);
        if (part.Drawn)
        {
            (Material, int, ShadowCastingMode, bool) key = (material, layer, shadows, like.receiveShadows);
            if (!_groups.TryGetValue(key, out JoinGroup group))
            {
                _groups[key] = group = new JoinGroup
                {
                    Material = material,
                    Layer = layer,
                    Receives = like.receiveShadows,
                    Shadows = castsWithOthers ? ShadowCastingMode.Off : shadows
                };
            }

            group.Add(points, at, part.Shift);
        }

        if (castsWithOthers && part.Shades)
        {
            _shadow ??= new JoinGroup
            {
                Material = material,
                Layer = layer,
                Shadows = ShadowCastingMode.ShadowsOnly,
                IsShadow = true
            };
            _shadow.Add(points.Shape, at, Vector2.zero);
        }

        if (RuleLog.Due("BlockGroups.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockGroups.Add", RuleLog.DetailSeconds, $"BlockGroups.Add: {material.name}, " +
                                                                            $"drawn={part.Drawn}, " +
                                                                            $"shades={part.Shades}, with " +
                                                                            $"others={castsWithOthers}");
        }
    }

    private static int CountOf(PieceParts.Part part)
    {
        bool wanted = part.Drawn || part.Shades;
        return RuleLog.Decision("BlockGroups.CountOf",
            wanted ? Mathf.Min(part.Mesh.subMeshCount, part.Materials.Length) : 0);
    }

    private static bool CastsWithOthers(ShadowCastingMode mode, Material material)
    {
        bool result = OneShadow && mode == ShadowCastingMode.On && PieceMaterials.IsSolid(material);
        return RuleLog.Decision("BlockGroups.CastsWithOthers", result);
    }
}
