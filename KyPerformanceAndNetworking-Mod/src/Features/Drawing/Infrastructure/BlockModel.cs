// BlockModel.cs - The joined models of one block of buildings, and the single pieces they stand for (REN-02).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The joined models of one block of buildings, and the single pieces they stand for (REN-02). There is one with
///     the finest models for a block near the player and one with simpler models for a far block. The two ways to draw
///     are swapped in one moment, so nothing is ever missing or drawn twice.
/// </summary>
internal sealed class BlockModel
{
    private const int BytesPerPoint = 60;
    private const int BytesPerShadowPoint = 28;
    private const int SmallNumbers = 65535;
    private readonly HashSet<LODGroup> _details = new();
    private readonly List<Mesh> _meshes = new();
    private readonly List<PieceParts.Part> _parts = new();
    private readonly HashSet<Renderer> _hidden = new();
    private readonly List<CombineInstance> _shadow = new();
    private Material _solid;
    private int _shadowLayer;
    private int _compared;
    private GameObject _one;

    /// <param name="place">The block.</param>
    /// <param name="near">With the finest models, for a player who stands beside it?</param>
    internal BlockModel((int X, int Y, int Z) place, bool near)
    {
        Place = place;
        IsNear = near;
        ModLog.Verbose($"BlockModel: {place}, near={near}");
    }

    /// <summary>One shadow for all solid materials of a block, unless a test wants the old way.</summary>
    internal static bool OneShadow { get; set; } = true;

    /// <summary>Does it have the finest models?</summary>
    internal bool IsNear { get; }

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
        var groups = new Dictionary<(Material, int, ShadowCastingMode, bool), List<CombineInstance>>();
        Vector3 center = new Vector3(Place.X + 0.5f, Place.Y + 0.5f, Place.Z + 0.5f) * CellRules.Side;
        var toCell = Matrix4x4.Translate(-center);
        foreach (WearNTear piece in pieces.Where(piece => piece != null))
        {
            int count = _parts.Count;
            Collect(PieceParts.Of(piece, tangent, CellRules.DetailDistance(IsNear), before), toCell, groups);
            if (_parts.Count > count)
            {
                // one that still chooses for a part of its own goes on
                var mine = new HashSet<Renderer>(_parts.Skip(count).Select(part => part.Renderer));
                _details.UnionWith(piece.GetComponentsInChildren<LODGroup>(false).Where(group =>
                    group.GetLODs().SelectMany(step => step.renderers).All(one => one == null || mine.Contains(one))));
            }

            yield return _parts.Count;
        }

        _hidden.UnionWith(_parts.Select(part => part.Renderer));
        _one = new GameObject($"KyPAN block {Place}");
        _one.SetActive(false);
        _one.transform.position = center;
        foreach (KeyValuePair<(Material, int, ShadowCastingMode, bool), List<CombineInstance>> group in groups)
        {
            Join(group.Key, group.Value);
            yield return _meshes.Count;
        }

        if (_shadow.Count > 0)
        {
            JoinShadow();
            yield return _meshes.Count;
        }

        ModLog.Verbose($"BlockModel.Build: {Place}, near={IsNear}, {_parts.Count} part(s) in {_meshes.Count} " +
                       $"model(s), {Bytes / 1024} KB");
    }

    private void Collect(List<PieceParts.Part> parts, Matrix4x4 toCell,
        Dictionary<(Material, int, ShadowCastingMode, bool), List<CombineInstance>> groups)
    {
        var drawn = parts?.Where(part => part.Drawn).ToList();
        if (drawn != null && drawn.TrueForAll(part => ReadableMeshes.Of(part.Mesh) != null))
        {
            _parts.AddRange(parts);
            foreach (PieceParts.Part part in drawn)
            {
                Mesh mesh = ReadableMeshes.Of(part.Mesh);
                for (int i = 0; i < Mathf.Min(mesh.subMeshCount, part.Materials.Length); i++)
                {
                    (Material, int layer, ShadowCastingMode shadowCastingMode, bool receiveShadows) key = (
                        part.Materials[i], part.Renderer.gameObject.layer, part.Renderer.shadowCastingMode,
                        part.Renderer.receiveShadows);
                    if (!groups.TryGetValue(key, out List<CombineInstance> group))
                    {
                        groups[key] = group = new List<CombineInstance>();
                    }

                    var one = new CombineInstance { mesh = mesh, subMeshIndex = i, transform = toCell * part.At };
                    group.Add(one);
                    if (CastsWithOthers(key.shadowCastingMode, part.Materials[i]))
                    {
                        _shadow.Add(one);
                        _solid ??= part.Materials[i];
                        _shadowLayer = key.layer;
                    }
                }
            }
        }

        if (RuleLog.Due("BlockModel.Collect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlockModel.Collect", RuleLog.DetailSeconds, $"BlockModel.Collect: {Place}, {drawn?.Count} " +
                                                                         $"drawn, {groups.Count} material(s)");
        }
    }

    private static bool CastsWithOthers(ShadowCastingMode mode, Material material)
    {
        bool result = OneShadow && mode == ShadowCastingMode.On && PieceParts.IsSolid(material);
        return RuleLog.Decision("BlockModel.CastsWithOthers", result);
    }

    // solid things throw the same shadow whatever they are made of, so one model does for all of them
    private void JoinShadow()
    {
        var mesh = new Mesh { name = "KyPAN shadow", indexFormat = IndexFormat.UInt32 };
        mesh.CombineMeshes(_shadow.ToArray(), true, true, false);
        mesh.RecalculateBounds();
        mesh.uv = null;
        mesh.uv2 = null;
        mesh.colors32 = null;
        mesh.tangents = null;
        _meshes.Add(mesh);
        Bytes += (long)mesh.vertexCount * BytesPerShadowPoint;
        mesh.UploadMeshData(true);
        var part = new GameObject(mesh.name) { layer = _shadowLayer };
        part.transform.SetParent(_one.transform, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _solid;
        renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        ModLog.Verbose($"BlockModel.JoinShadow: {Place}, {_shadow.Count} part(s)");
        _shadow.Clear();
    }

    private void Join((Material Material, int Layer, ShadowCastingMode Shadows, bool Receives) kind,
        List<CombineInstance> group)
    {
        int points = group.Sum(one => one.mesh.GetSubMesh(one.subMeshIndex).vertexCount);
        var mesh = new Mesh
        {
            name = $"KyPAN {kind.Material.name}",
            indexFormat = points > SmallNumbers ? IndexFormat.UInt32 : IndexFormat.UInt16
        };
        mesh.CombineMeshes(group.ToArray(), true, true, false);
        mesh.RecalculateBounds();
        _meshes.Add(mesh);
        Vector3 size = mesh.bounds.size;

        // one broken model would make the whole block vanish, or be drawn always
        if (!(size.x < CellRules.Side * 4f) || !(size.y < CellRules.Side * 4f) || !(size.z < CellRules.Side * 4f))
        {
            IsBroken = true;
            ModLog.Info($"A block of buildings stays as it is: the joined model of {kind.Material.name} is {size} " +
                        $"large.");
        }

        Bytes += (long)mesh.vertexCount * BytesPerPoint;
        mesh.UploadMeshData(true);
        var part = new GameObject(mesh.name) { layer = kind.Layer };
        part.transform.SetParent(_one.transform, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = kind.Material;
        renderer.shadowCastingMode = CastsWithOthers(kind.Shadows, kind.Material)
            ? ShadowCastingMode.Off
            : kind.Shadows;
        renderer.receiveShadows = kind.Receives;
        ModLog.Verbose($"BlockModel.Join: {kind.Material.name}, {group.Count} part(s), {points} point(s)");
    }
}
