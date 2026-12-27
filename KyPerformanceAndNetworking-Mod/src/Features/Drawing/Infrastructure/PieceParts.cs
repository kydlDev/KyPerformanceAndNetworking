// PieceParts.cs - What of a piece may be drawn together with others? (REN-01)

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     What of a piece may be drawn together with others (REN-01)? All of walls, floors, beams and roofs, and of
///     furniture the parts that never change. Everything that opens, burns, holds something, has text or is see-through
///     stays with the game.
/// </summary>
internal static class PieceParts
{
    private const string PlainShader = "Standard";
    private const string OwnPlace = "_TriplanarLocalPos";
    private const string Holes = "_ALPHATEST_ON";
    private const string Moves = "_VALUENOISEVERTEX_ON";
    private const string Sides = "_Cull";
    private const float BackHidden = 2f;

    // a piece that flattens or mirrors its model needs other corners
    private const float LeastScale = 0.01f;

    // a tool of the game's makers that was left on walls, floors and roofs; it does nothing in the game
    private const string LeftOverTool = "SimpleMeshCombine";

    // none of them moves a corner or looks at the place of its own model; lanterns and braziers use the engine's own
    private static readonly string[] Shaders = { "Custom/Piece", PlainShader, "Standard TwoSided" };

    private static readonly Type[] KnownTypes =
    {
        typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(Piece), typeof(WearNTear), typeof(ZNetView),
        typeof(LODGroup), typeof(ParticleSystem), typeof(ParticleSystemRenderer), typeof(MaterialManNotifier),
        typeof(RandomPieceRotation), typeof(RandomMaterialValues)
    };

    private static readonly HashSet<Transform> None = new();

    private static readonly Dictionary<int, bool> Plain = new();
    private static readonly Dictionary<int, bool> Still = new();
    private static readonly List<Component> Found = new();
    private static readonly List<Material> Now = new();

    /// <summary>
    ///     Furniture too? Off: it took much memory and gained nothing (2026-12-25); tests can ask for it.
    /// </summary>
    internal static bool FurnitureToo { get; set; }

    /// <summary>A test puts far pieces to sleep: their blocks stay as they are.</summary>
    internal static bool AsleepToo { get; set; }

    /// <summary>Expected outcome: everything the piece shows from afar; null when it stays with the game.</summary>
    /// <param name="piece">The piece.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    /// <param name="distance">For a player so many metres away.</param>
    /// <param name="before">A joined model that stands for the piece now; may be null.</param>
    internal static List<Part> Of(WearNTear piece, float tangent, float distance, BlockModel before)
    {
        List<Part> parts = null;
        bool plain = IsPlain(piece);
        if (plain || (FurnitureToo && IsStill(piece)))
        {
            HashSet<Transform> living = plain ? None : LivingParts.Of(piece.gameObject);
            MeshRenderer[] all = piece.GetComponentsInChildren<MeshRenderer>(false)
                .Where(one => one.enabled || (before != null && before.Hides(one)))
                .Where(one => !LivingParts.Has(living, one.transform) && MayBeJoined(one)).ToArray();
            parts = all.Length > 0 ? Shown(piece, all, tangent, distance) : null;
        }

        if (RuleLog.Due("PieceParts.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.Of", RuleLog.DetailSeconds, $"PieceParts.Of: {piece.name}, {parts?.Count} " +
                                                                  $"part(s)");
        }

        return parts;
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"PieceParts.Forget: {Plain.Count} kind(s)");
        Plain.Clear();
        Still.Clear();
        LivingParts.Forget();
        Found.Clear();
        Now.Clear();
    }

    /// <summary>Is it a wall, floor, beam or roof that never changes?</summary>
    internal static bool IsPlain(WearNTear piece)
    {
        int kind = Utils.GetPrefabName(piece.gameObject).GetStableHashCode();
        if (!Plain.TryGetValue(kind, out bool plain))
        {
            Found.Clear();
            piece.GetComponentsInChildren(true, Found);
            plain = Found.TrueForAll(IsKnown);
            Plain[kind] = plain;
            RuleLog.Verbose($"PieceParts.IsPlain: {piece.name} is plain={plain}");
        }

        if (RuleLog.Due("PieceParts.IsPlain.Known", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.IsPlain.Known", RuleLog.DetailSeconds, $"PieceParts.IsPlain.Known: " +
                                                                             $"{piece.name}, returns {plain}");
        }

        return plain;
    }

    private static bool IsStill(WearNTear piece)
    {
        int kind = Utils.GetPrefabName(piece.gameObject).GetStableHashCode();
        if (!Still.TryGetValue(kind, out bool still))
        {
            Still[kind] = still = LivingParts.StandsStill(piece.gameObject);
        }

        return RuleLog.Decision("PieceParts.IsStill", still);
    }

    internal static bool IsKnown(Component part)
    {
        bool result = part is Collider || (part != null && (KnownTypes.Contains(part.GetType()) ||
                                                            part.GetType().Name == LeftOverTool));
        return RuleLog.Decision("PieceParts.IsKnown", result);
    }

    private static bool MayBeJoined(MeshRenderer part)
    {
        Matrix4x4 at = part.transform.localToWorldMatrix;
        Vector3 scale = part.transform.lossyScale;
        bool joined = TextureShift.IsAll(part, out Vector2 shift) &&
                      (shift == Vector2.zero || Array.TrueForAll(part.sharedMaterials, TextureShift.IsPlain)) &&
                      part.additionalVertexStreams == null && at.determinant > 0f &&
                      Mathf.Min(scale.x, scale.y, scale.z) > LeastScale &&
                      part.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null &&
                      Array.TrueForAll(part.sharedMaterials, IsPieceMaterial);
        if (RuleLog.Due("PieceParts.MayBeJoined", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.MayBeJoined", RuleLog.DetailSeconds, $"PieceParts.MayBeJoined: {part.name}, " +
                                                                           $"returns {joined}");
        }

        return joined;
    }

    // a pattern that starts at the piece's own corner would start at the block's corner
    internal static bool IsPieceMaterial(Material material)
    {
        bool result = material != null && Shaders.Contains(material.shader.name) &&
                      material.renderQueue <= (int)RenderQueue.GeometryLast &&
                      (!material.HasProperty(OwnPlace) || material.GetFloat(OwnPlace) <= 0f);
        return RuleLog.Decision("PieceParts.IsPieceMaterial", result);
    }

    /// <summary>
    ///     Is its shadow the same as that of any other solid material? Not with holes, with a thin sheet that is seen
    ///     from both sides, or when the shader moves the corners.
    /// </summary>
    internal static bool IsSolid(Material material)
    {
        bool result = !material.IsKeywordEnabled(Holes) && !material.IsKeywordEnabled(Moves) &&
                      (material.HasProperty(Sides)
                          ? Mathf.Approximately(material.GetFloat(Sides), BackHidden)
                          : material.shader.name == PlainShader);
        return RuleLog.Decision("PieceParts.IsSolid", result);
    }

    private static List<Part> Shown(WearNTear piece, MeshRenderer[] all, float tangent, float distance)
    {
        var drawn = new HashSet<Renderer>(all);
        foreach (LODGroup group in piece.GetComponentsInChildren<LODGroup>(false))
        {
            LOD[] steps = group.GetLODs();
            float size = group.size * group.transform.lossyScale.y;
            int step = CellRules.DetailStep(size, distance, tangent, QualitySettings.lodBias,
                steps.Select(one => one.screenRelativeTransitionHeight).ToArray());
            var kept = new HashSet<Renderer>(steps.Length == 0 ? Array.Empty<Renderer>() : steps[step].renderers);
            drawn.RemoveWhere(one => !kept.Contains(one) && steps.Any(other => other.renderers.Contains(one)));
        }

        var parts = all.Select(one => new Part
        {
            Renderer = one,
            Drawn = drawn.Contains(one),
            Mesh = one.GetComponent<MeshFilter>().sharedMesh,
            Materials = one.sharedMaterials,
            At = one.transform.localToWorldMatrix,
            Shift = TextureShift.IsAll(one, out Vector2 shift) ? shift : Vector2.zero
        }).ToList();
        if (RuleLog.Due("PieceParts.Shown", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.Shown", RuleLog.DetailSeconds, $"PieceParts.Shown: {piece.name}, {drawn.Count} " +
                                                                     $"of {all.Length} drawn");
        }

        return parts;
    }

    /// <summary>One model of a piece.</summary>
    internal sealed class Part
    {
        internal MeshRenderer Renderer { get; set; }

        /// <summary>The model of the kind, for a piece that is only known by its record; otherwise null.</summary>
        internal MeshRenderer Kind { get; set; }

        /// <summary>False for a model the game shows only at another distance.</summary>
        internal bool Drawn { get; set; }

        internal Mesh Mesh { get; set; }

        internal Material[] Materials { get; set; }

        internal Matrix4x4 At { get; set; }

        /// <summary>How far the game moved the texture of this one piece.</summary>
        internal Vector2 Shift { get; set; }

        /// <summary>Is it still what was joined? Its own drawing is switched off, so that says nothing.</summary>
        internal bool IsSame()
        {
            Now.Clear();
            bool same = Renderer != null && (AsleepToo || Renderer.gameObject.activeInHierarchy) &&
                        TextureShift.IsAll(Renderer, out Vector2 shift) && shift == Shift &&
                        Renderer.transform.localToWorldMatrix.Equals(At);
            if (same)
            {
                Renderer.GetSharedMaterials(Now);
                same = Now.Count == Materials.Length;

                // hundreds of times in a frame, so nothing is made for it
                for (int i = 0; same && i < Materials.Length; i++)
                {
                    same = ReferenceEquals(Now[i], Materials[i]);
                }
            }

            if (RuleLog.Due("PieceParts.IsSame", RuleLog.DetailSeconds))
            {
                RuleLog.Every("PieceParts.IsSame", RuleLog.DetailSeconds, $"PieceParts.IsSame: returns {same}");
            }

            return same;
        }
    }
}
