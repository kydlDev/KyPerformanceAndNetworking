// BuildingCell.cs - One block of buildings: its pieces, or one model for all of them (REN-02).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     One block of buildings: its pieces, or one model for all of them (REN-02). The two are swapped in one moment, so
///     nothing is ever missing or drawn twice.
/// </summary>
internal sealed class BuildingCell
{
    private const int BytesPerPoint = 60;
    private const int SmallNumbers = 65535;
    private readonly List<LODGroup> _details = new();
    private readonly List<Mesh> _meshes = new();
    private readonly List<PieceParts.Part> _parts = new();

    private readonly HashSet<WearNTear> _pieces = new();
    private GameObject _one;

    internal BuildingCell((int X, int Y, int Z) place)
    {
        Place = place;
        ModLog.Verbose($"BuildingCell: {place}");
    }

    internal (int X, int Y, int Z) Place { get; }

    internal int Count => _pieces.Count;

    internal double ChangedAt { get; private set; }

    /// <summary>Is there one model for the block?</summary>
    internal bool IsBuilt => _one != null;

    /// <summary>Is the one model shown?</summary>
    internal bool IsOne { get; private set; }

    /// <summary>Joining it went wrong once: it stays with the game.</summary>
    internal bool IsBroken { get; private set; }

    /// <summary>About how much memory of the graphics card the one model takes.</summary>
    internal long Bytes { get; private set; }

    internal void Add(WearNTear piece, double now)
    {
        _pieces.Add(piece);
        Dissolve(now);
        if (RuleLog.Due("BuildingCell.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Add", RuleLog.DetailSeconds, $"BuildingCell.Add: {Place}, {_pieces.Count} " +
                                                                     $"piece(s)");
        }
    }

    internal void Remove(WearNTear piece, double now)
    {
        _pieces.Remove(piece);
        Dissolve(now);
        if (RuleLog.Due("BuildingCell.Remove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Remove", RuleLog.DetailSeconds, $"BuildingCell.Remove: {Place}, " +
                                                                        $"{_pieces.Count} piece(s)");
        }
    }

    /// <summary>Back to single pieces; the one model is thrown away.</summary>
    internal void Dissolve(double now)
    {
        Show(false);
        ChangedAt = now;
        Object.Destroy(_one);
        _one = null;
        _meshes.ForEach(Object.Destroy);
        _meshes.Clear();
        _parts.Clear();
        _details.Clear();
        Bytes = 0L;
        if (RuleLog.Due("BuildingCell.Dissolve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Dissolve", RuleLog.DetailSeconds, $"BuildingCell.Dissolve: {Place}");
        }
    }

    /// <summary>Is every piece still what was joined?</summary>
    internal bool IsSame()
    {
        bool same = _parts.TrueForAll(part => part.IsSame());
        if (RuleLog.Due("BuildingCell.IsSame", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.IsSame", RuleLog.DetailSeconds, $"BuildingCell.IsSame: {Place}, " +
                                                                        $"{_parts.Count} part(s), returns {same}");
        }

        return same;
    }

    internal void Show(bool one)
    {
        bool changes = _one != null && one != IsOne;
        if (changes)
        {
            IsOne = one;
            _one.SetActive(one);

            // the engine would go on choosing between the models of a piece that is not drawn
            foreach (LODGroup detail in _details.Where(detail => detail != null))
            {
                detail.enabled = !one;
            }

            foreach (PieceParts.Part part in _parts.Where(part => part.Renderer != null))
            {
                part.Renderer.enabled = !one;
            }
        }

        if (RuleLog.Due("BuildingCell.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Show", RuleLog.DetailSeconds, $"BuildingCell.Show: {Place}, one={one}, " +
                                                                      $"changes={changes}");
        }
    }

    /// <summary>
    ///     Joins the pieces, one material after the other. Every step may take a moment; the caller decides how many
    ///     fit into a frame.
    /// </summary>
    internal IEnumerator<int> Build(float tangent)
    {
        var groups = new Dictionary<(Material, int, ShadowCastingMode, bool), List<CombineInstance>>();
        Vector3 center = new Vector3(Place.X + 0.5f, Place.Y + 0.5f, Place.Z + 0.5f) * CellRules.Side;
        var toCell = Matrix4x4.Translate(-center);
        foreach (WearNTear piece in _pieces.Where(piece => piece != null).ToList())
        {
            int before = _parts.Count;
            Collect(PieceParts.Of(piece, tangent), toCell, groups);
            if (_parts.Count > before)
            {
                _details.AddRange(piece.GetComponentsInChildren<LODGroup>(false).Where(detail => detail.enabled));
            }

            yield return _parts.Count;
        }

        _one = new GameObject($"KyPAN block {Place}");
        _one.SetActive(false);
        _one.transform.position = center;
        foreach (KeyValuePair<(Material, int, ShadowCastingMode, bool), List<CombineInstance>> group in groups)
        {
            Join(group.Key, group.Value);
            yield return _meshes.Count;
        }

        ModLog.Verbose($"BuildingCell.Build: {Place}, {_parts.Count} part(s) in {_meshes.Count} model(s), " +
                       $"{Bytes / 1024} KB");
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

                    group.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = toCell * part.At });
                }
            }
        }

        if (RuleLog.Due("BuildingCell.Collect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Collect", RuleLog.DetailSeconds, $"BuildingCell.Collect: {Place}, " +
                                                                         $"{drawn?.Count} drawn, {groups.Count} " +
                                                                         $"material(s)");
        }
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
        renderer.shadowCastingMode = kind.Shadows;
        renderer.receiveShadows = kind.Receives;
        ModLog.Verbose($"BuildingCell.Join: {kind.Material.name}, {group.Count} part(s), {points} point(s)");
    }
}
