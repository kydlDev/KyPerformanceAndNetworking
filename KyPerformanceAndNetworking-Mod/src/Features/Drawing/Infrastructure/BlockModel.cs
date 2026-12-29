// BlockModel.cs - The joined models of one block of buildings, and the single pieces they stand for (REN-02).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The joined models of one block of buildings, and the single pieces they stand for (REN-02). There is one with
///     the finest models for a block near the player, others with simpler ones for far blocks. The two ways to draw are
///     swapped in one moment, so nothing is ever missing or drawn twice.
/// </summary>
internal sealed class BlockModel
{
    // a block is not larger than so many cells
    private const float MostCells = 4f;

    /// <summary>A step that has nothing to do before another thread is done.</summary>
    internal const int Waits = -1;

    private readonly HashSet<LODGroup> _details = new();
    private readonly List<Mesh> _meshes = new();
    private readonly List<PieceParts.Part> _parts = new();
    private int _compared;
    private HashSet<Renderer> _hidden = new();
    private GameObject _one;
    private JoinGroup _shadow;
    private JoinWork _work;

    /// <param name="place">The block.</param>
    /// <param name="detail">Which models of the pieces it is made of.</param>
    internal BlockModel((int X, int Y, int Z) place, BlockDetail detail)
    {
        Place = place;
        Detail = detail;
        ModLog.Verbose($"BlockModel: {place}, {detail}");
    }

    /// <summary>One shadow for all solid materials of a block, unless a test wants the old way.</summary>
    internal static bool OneShadow { get; set; } = true;

    /// <summary>Which models of the pieces it is made of.</summary>
    internal BlockDetail Detail { get; }

    internal bool IsShown { get; private set; }

    /// <summary>Joining it went wrong: the block stays with the game.</summary>
    internal bool IsBroken { get; private set; }

    /// <summary>About how much memory of the graphics card it takes.</summary>
    internal long Bytes { get; private set; }

    private (int X, int Y, int Z) Place { get; }

    /// <summary>Is the model of a piece only switched off because this one stands for it?</summary>
    internal bool Hides(Renderer part)
    {
        return RuleLog.Decision("BlockModel.Hides", IsShown && _hidden.Contains(part));
    }

    /// <summary>Is every piece still what was joined?</summary>
    internal bool IsSame()
    {
        bool same = _parts.TrueForAll(part => part.IsSame());
        if (RuleLog.Due("BlockModel.IsSame", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockModel.IsSame", RuleLog.DetailSeconds, $"BlockModel.IsSame: {Place}, {_parts.Count} " +
                                                                      $"part(s), returns {same}");
        }

        return same;
    }

    /// <summary>Compares the next pieces with what was joined, and says so after the last one.</summary>
    internal Likeness Compare(int parts)
    {
        int end = Mathf.Min(_parts.Count, _compared + parts);
        while (_compared < end && _parts[_compared].IsSame())
        {
            _compared++;
        }

        Likeness result = Likeness.Open;
        if (_compared < end)
        {
            result = Likeness.Different;
        }
        else if (end == _parts.Count)
        {
            result = Likeness.Same;
            _compared = 0;
        }
        else
        {
            // the rest in the next frames
        }

        return RuleLog.Decision("BlockModel.Compare", result);
    }

    internal void Show(bool shown)
    {
        bool changes = _one != null && shown != IsShown;
        if (changes)
        {
            IsShown = shown;
            _one.SetActive(shown);

            // the engine would go on choosing between the models of a piece that is not drawn
            foreach (LODGroup detail in _details.Where(detail => detail != null))
            {
                detail.enabled = !shown;
            }

            foreach (PieceParts.Part part in _parts.Where(part => part.Renderer != null))
            {
                part.Renderer.enabled = !shown;
            }
        }

        if (RuleLog.Due("BlockModel.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockModel.Show", RuleLog.DetailSeconds, $"BlockModel.Show: {Place}, shown={shown}, " +
                                                                    $"changes={changes}");
        }
    }

    /// <summary>The single pieces are back and the joined models are thrown away.</summary>
    internal void Destroy()
    {
        Show(false);
        PieceParts.GiveBack(_parts);
        _work?.GiveUp();
        _work = null;
        Object.Destroy(_one);
        _one = null;
        _meshes.ForEach(Object.Destroy);
        if (RuleLog.Due("BlockModel.Destroy", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockModel.Destroy", RuleLog.DetailSeconds, $"BlockModel.Destroy: {Place}, " +
                                                                       $"{_meshes.Count} model(s)");
        }
    }

    /// <summary>
    ///     Joins the pieces, one material after the other. Every step may take a moment; the caller decides how many
    ///     fit into a frame.
    /// </summary>
    /// <param name="pieces">The pieces of the block.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    /// <param name="before">What is shown for the block now; may be null.</param>
    internal IEnumerator<int> Build(List<WearNTear> pieces, float tangent, BlockModel before)
    {
        var groups = new Dictionary<(Material, int, ShadowCastingMode, bool), JoinGroup>();
        Vector3 center = new Vector3(Place.X + 0.5f, Place.Y + 0.5f, Place.Z + 0.5f) * CellRules.Side;
        var toCell = Matrix4x4.Translate(-center);
        foreach (WearNTear piece in pieces.Where(piece => piece != null))
        {
            int count = _parts.Count;
            Collect(PieceParts.Of(piece, tangent, CellRules.DetailDistance(Detail), before), toCell, groups);
            if (_parts.Count > count)
            {
                PieceParts.AddChoosers(_details);
            }

            yield return _parts.Count;
        }

        // with the right size from the start it does not grow in steps
        _hidden = new HashSet<Renderer>(_parts.Count);
        foreach (PieceParts.Part part in _parts)
        {
            _hidden.Add(part.Renderer);
        }

        ModLog.Verbose($"BlockModel.Build: {Place}, {_parts.Count} part(s) of {groups.Count} material(s)");
        IEnumerator<int> rest = Join(groups, center);
        while (rest.MoveNext())
        {
            yield return rest.Current;
        }
    }

    /// <summary>The same for pieces that do not exist yet, from what their records tell (REN-36).</summary>
    /// <param name="records">The pieces of the block.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    internal IEnumerator<int> Build(List<ZDO> records, float tangent)
    {
        var groups = new Dictionary<(Material, int, ShadowCastingMode, bool), JoinGroup>();
        Vector3 center = new Vector3(Place.X + 0.5f, Place.Y + 0.5f, Place.Z + 0.5f) * CellRules.Side;
        var toCell = Matrix4x4.Translate(-center);
        foreach (ZDO record in records.Where(record => record.IsValid()))
        {
            Collect(RecordParts.Of(record, tangent, CellRules.DetailDistance(Detail)), toCell, groups);
            yield return _parts.Count;
        }

        ModLog.Verbose($"BlockModel.Build: {Place}, {_parts.Count} part(s) of {groups.Count} material(s)");
        IEnumerator<int> rest = Join(groups, center);
        while (rest.MoveNext())
        {
            yield return rest.Current;
        }
    }

    private IEnumerator<int> Join(Dictionary<(Material, int, ShadowCastingMode, bool), JoinGroup> groups,
        Vector3 center)
    {
        _one = new GameObject($"KyPAN block {Place}");
        _one.SetActive(false);
        _one.transform.position = center;
        var all = groups.Values.Concat(_shadow == null ? Array.Empty<JoinGroup>() : new[] { _shadow }).ToList();
        var work = new JoinWork(all);
        _work = work;
        work.Begin();
        while (!work.IsReady)
        {
            yield return Waits;
        }

        IsBroken = work.HasFailed;
        foreach (JoinGroup group in all.Where(group => !work.HasFailed && group.Points > 0))
        {
            Put(group, work.MeshOf(group));
            yield return _meshes.Count;
        }

        work.End();
        _work = null;
        ModLog.Verbose($"BlockModel.Join: {Place}, {Detail}, {_parts.Count} part(s) in {_meshes.Count} model(s), " +
                       $"{Bytes / Units.BytesPerKilobyte} KB");
    }

    private void Collect(List<PieceParts.Part> parts, Matrix4x4 toCell,
        Dictionary<(Material, int, ShadowCastingMode, bool), JoinGroup> groups)
    {
        // thousands of pieces in a second, so no lists of its own
        bool joins = parts != null;
        for (int i = 0; joins && i < parts.Count; i++)
        {
            joins = (!parts[i].Drawn && !parts[i].Shades) || HasPoints(parts[i]);
        }

        if (joins)
        {
            _parts.AddRange(parts);
            foreach (PieceParts.Part part in parts)
            {
                int count = CountOf(part);
                for (int i = 0; i < count; i++)
                {
                    Collect(part, i, toCell * part.At, groups);
                }
            }
        }

        if (RuleLog.Due("BlockModel.Collect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockModel.Collect", RuleLog.DetailSeconds, $"BlockModel.Collect: {Place}, {parts?.Count} " +
                                                                       $"model(s), joins={joins}, {groups.Count} " +
                                                                       $"material(s)");
        }
    }

    private void Collect(PieceParts.Part part, int i, Matrix4x4 at,
        Dictionary<(Material, int, ShadowCastingMode, bool), JoinGroup> groups)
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
            if (!groups.TryGetValue(key, out JoinGroup group))
            {
                groups[key] = group = new JoinGroup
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

        if (RuleLog.Due("BlockModel.Collect.Part", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockModel.Collect.Part", RuleLog.DetailSeconds, $"BlockModel.Collect: {material.name}, " +
                                                                            $"drawn={part.Drawn}, " +
                                                                            $"shades={part.Shades}, with " +
                                                                            $"others={castsWithOthers}");
        }
    }

    private static int CountOf(PieceParts.Part part)
    {
        bool wanted = part.Drawn || part.Shades;
        return RuleLog.Decision("BlockModel.CountOf",
            wanted ? Mathf.Min(part.Mesh.subMeshCount, part.Materials.Length) : 0);
    }

    private static bool HasPoints(PieceParts.Part part)
    {
        bool result = true;
        for (int i = 0; result && i < Mathf.Min(part.Mesh.subMeshCount, part.Materials.Length); i++)
        {
            result = ModelPoints.Of(part.Mesh, i) != null;
        }

        return RuleLog.Decision("BlockModel.HasPoints", result);
    }

    private static bool CastsWithOthers(ShadowCastingMode mode, Material material)
    {
        bool result = OneShadow && mode == ShadowCastingMode.On && PieceParts.IsSolid(material);
        return RuleLog.Decision("BlockModel.CastsWithOthers", result);
    }

    // solid things throw the same shadow whatever they are made of, so one model does for all of them
    private void Put(JoinGroup group, Mesh mesh)
    {
        mesh.name = group.IsShadow ? "KyPAN shadow" : $"KyPAN {group.Material.name}";
        _meshes.Add(mesh);
        Vector3 size = group.Bounds.size;

        // one broken model would make the whole block vanish, or be drawn always
        const float Most = CellRules.Side * MostCells;
        if (!(size.x < Most) || !(size.y < Most) || !(size.z < Most))
        {
            IsBroken = true;
            ModLog.Info($"A block of buildings stays as it is: the joined model of {mesh.name} is {size} large.");
        }

        Bytes += group.Bytes;
        var part = new GameObject(mesh.name) { layer = group.Layer };
        part.transform.SetParent(_one.transform, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = group.Material;
        renderer.shadowCastingMode = group.Shadows;
        renderer.receiveShadows = group.Receives;
        ModLog.Verbose($"BlockModel.Put: {mesh.name}, {group.Parts.Count} part(s), {group.Points} point(s)");
    }
}
