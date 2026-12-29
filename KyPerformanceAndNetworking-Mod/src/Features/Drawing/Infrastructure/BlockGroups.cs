// BlockGroups.cs - The parts of one block, sorted by what can be drawn in one go (REN-02).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The parts of one block, sorted by what can be drawn in one go (REN-02).</summary>
internal sealed class BlockGroups
{
    private readonly Dictionary<(Mesh, int, Material, ShadowCastingMode), CopyGroup> _copies = new();
    private readonly Dictionary<(Material, int, ShadowCastingMode, bool), JoinGroup> _groups = new();
    private JoinGroup _shadow;

    /// <summary>One shadow for all solid materials of a block, unless a test wants the old way.</summary>
    internal static bool OneShadow { get; set; } = true;

    internal int Count => _groups.Count;

    /// <summary>Those that are not joined but drawn as copies (REN-22); known after <see cref="All" />.</summary>
    internal List<CopyGroup> Copies { get; } = new();

    /// <summary>All of them, the common shadow last.</summary>
    /// <param name="toBlock">From the world to the middle of the block.</param>
    internal List<JoinGroup> All(Matrix4x4 toBlock)
    {
        foreach (CopyGroup group in _copies.Values)
        {
            Settle(group, toBlock);
        }

        _copies.Clear();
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

    // one shadow for all materials
    private void Shade(Material material, int layer, PointSource points, Matrix4x4 at)
    {
        _shadow ??= new JoinGroup
        {
            Material = material,
            Layer = layer,
            Shadows = ShadowCastingMode.ShadowsOnly,
            IsShadow = true
        };
        _shadow.Add(points.Shape, at, Vector2.zero);
        RuleLog.Decision("BlockGroups.Shade", layer);
    }

    private void Add(PieceParts.Part part, int i, Matrix4x4 at)
    {
        Material material = part.Materials[i];
        PointSource points = ModelPoints.Of(part.Mesh, i);
        MeshRenderer like = part.Kind != null ? part.Kind : part.Renderer;
        ShadowCastingMode shadows = like.shadowCastingMode;
        int layer = like.gameObject.layer;
        bool castsWithOthers = CastsWithOthers(shadows, material);
        ShadowCastingMode own = castsWithOthers ? ShadowCastingMode.Off : shadows;
        if (part.Drawn && part.Shift == Vector2.zero && EqualPieces.Fits(material))
        {
            Keep(part, i, own, like);
        }
        else if (part.Drawn)
        {
            GroupOf(material, layer, own, like.receiveShadows).Add(points, at, part.Shift);
        }
        else
        {
            // it only throws a shadow from here
        }

        if (castsWithOthers && part.Shades)
        {
            Shade(material, layer, points, at);
        }

        if (RuleLog.Due("BlockGroups.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockGroups.Add", RuleLog.DetailSeconds, $"BlockGroups.Add: {material.name}, " +
                                                                    $"drawn={part.Drawn}, shades={part.Shades}, with " +
                                                                    $"others={castsWithOthers}");
        }
    }

    private JoinGroup GroupOf(Material material, int layer, ShadowCastingMode shadows, bool receives)
    {
        (Material, int, ShadowCastingMode, bool) key = (material, layer, shadows, receives);
        if (!_groups.TryGetValue(key, out JoinGroup group))
        {
            _groups[key] = group = new JoinGroup
            {
                Material = material,
                Layer = layer,
                Receives = receives,
                Shadows = shadows
            };
        }

        return RuleLog.Decision("BlockGroups.GroupOf", group);
    }

    // whether it is worth it is only known when all parts are there
    private void Keep(PieceParts.Part part, int i, ShadowCastingMode shadows, MeshRenderer like)
    {
        (Mesh, int, Material, ShadowCastingMode) key = (part.Mesh, i, part.Materials[i], shadows);
        if (!_copies.TryGetValue(key, out CopyGroup group))
        {
            _copies[key] = group = new CopyGroup
            {
                Mesh = part.Mesh,
                SubMesh = i,
                Material = part.Materials[i],
                Layer = like.gameObject.layer,
                Receives = like.receiveShadows,
                Shadows = shadows
            };
        }

        group.Add(part);
        RuleLog.Decision("BlockGroups.Keep", _copies.Count);
    }

    // copies of a heavy model, or joined like everything else
    private void Settle(CopyGroup group, Matrix4x4 toBlock)
    {
        PointSource points = ModelPoints.Of(group.Mesh, group.SubMesh);
        // on the card a copy costs next to nothing, so everything that can be one is one
        bool copies = CardCopies.Works || CopyRules.IsWorthIt(points.Places.Length, group.Count);
        if (copies)
        {
            group.Close();
            Copies.Add(group);
        }
        else
        {
            JoinGroup joined = GroupOf(group.Material, group.Layer, group.Shadows, group.Receives);
            foreach (PieceParts.Part part in group.Parts)
            {
                joined.Add(points, toBlock * part.At, Vector2.zero);
            }
        }

        RuleLog.Decision("BlockGroups.Settle", copies);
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
