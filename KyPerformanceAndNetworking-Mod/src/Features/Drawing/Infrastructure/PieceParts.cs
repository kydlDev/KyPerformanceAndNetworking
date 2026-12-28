// PieceParts.cs - What of a piece may be drawn together with others? (REN-01)

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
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

    private const int MostSpare = 50000;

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

    private static readonly AccessTools.FieldRef<WearNTear, ZNetView> ViewOf =
        AccessTools.FieldRefAccess<WearNTear, ZNetView>("m_nview");

    // made once: thousands of pieces are looked at every second while a base comes up
    private static readonly Predicate<Material> Fits = IsPieceMaterial;
    private static readonly Predicate<Material> StaysPlain = TextureShift.IsPlain;
    private static readonly Predicate<LOD> OnlyOfThese = IsOnlyOfThese;
    private static readonly Predicate<Renderer> OneOfThese = IsOneOfThese;

    private static readonly Dictionary<int, bool> Plain = new();
    private static readonly Dictionary<int, bool> Still = new();
    private static readonly List<Component> Found = new();
    private static readonly List<Material> Now = new();
    private static readonly Dictionary<Material, bool> Joined = new();
    private static readonly Dictionary<Material, bool> Solid = new();

    // of the piece that was looked at last
    private static readonly List<MeshRenderer> Models = new();
    private static readonly List<LODGroup> Choosers = new();
    private static readonly List<LOD[]> Steps = new();
    private static readonly HashSet<Renderer> Seen = new();
    private static readonly HashSet<Renderer> Shading = new();

    // of blocks that are gone
    private static readonly Stack<Part> Spare = new();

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
            FindModels(piece, living, before);
            parts = Models.Count > 0 ? Shown(piece, tangent, distance) : null;
        }

        if (RuleLog.Due("PieceParts.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.Of", RuleLog.DetailSeconds, $"PieceParts.Of: {piece.name}, {parts?.Count} " +
                                                                  $"part(s)");
        }

        return parts;
    }

    /// <summary>
    ///     Nobody needs these any more. A walk through a very large base makes and replaces blocks all the time, and
    ///     new objects for all their models were millions of bytes of garbage in a second.
    /// </summary>
    internal static void GiveBack(List<Part> parts)
    {
        int before = parts.Count;
        for (int i = 0; i < parts.Count && Spare.Count < MostSpare; i++)
        {
            // one that is only known by its record shares its list of materials with all of its kind
            if (parts[i].Kind == null)
            {
                parts[i].Renderer = null;
                parts[i].Mesh = null;
                Spare.Push(parts[i]);
            }
        }

        parts.Clear();
        if (RuleLog.Due("PieceParts.GiveBack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.GiveBack", RuleLog.DetailSeconds, $"PieceParts.GiveBack: {before} model(s), " +
                                                                        $"{Spare.Count} spare");
        }
    }

    /// <summary>
    ///     What chooses between the models of the piece that was looked at last. One that still chooses for a part of
    ///     its own goes on.
    /// </summary>
    internal static void AddChoosers(HashSet<LODGroup> to)
    {
        for (int i = 0; i < Choosers.Count; i++)
        {
            if (Array.TrueForAll(Steps[i], OnlyOfThese))
            {
                to.Add(Choosers[i]);
            }
        }

        if (RuleLog.Due("PieceParts.AddChoosers", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.AddChoosers", RuleLog.DetailSeconds, $"PieceParts.AddChoosers: " +
                                                                           $"{Choosers.Count} here, {to.Count} now");
        }
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"PieceParts.Forget: {Plain.Count} kind(s)");
        Plain.Clear();
        Still.Clear();
        LivingParts.Forget();
        Found.Clear();
        Now.Clear();
        Joined.Clear();
        Solid.Clear();
        Models.Clear();
        Choosers.Clear();
        Steps.Clear();
        Seen.Clear();
        Shading.Clear();
        Spare.Clear();
    }

    // the record knows the kind as a number; a name would be a new text each time
    private static int KindOf(WearNTear piece)
    {
        ZNetView view = ViewOf(piece);
        ZDO record = view != null ? view.GetZDO() : null;
        return RuleLog.Decision("PieceParts.KindOf",
            record?.GetPrefab() ?? Utils.GetPrefabName(piece.gameObject).GetStableHashCode());
    }

    /// <summary>Is it a wall, floor, beam or roof that never changes?</summary>
    internal static bool IsPlain(WearNTear piece)
    {
        int kind = KindOf(piece);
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
        int kind = KindOf(piece);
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

    private static void FindModels(WearNTear piece, HashSet<Transform> living, BlockModel before)
    {
        piece.GetComponentsInChildren(false, Models);
        int kept = 0;
        for (int i = 0; i < Models.Count; i++)
        {
            MeshRenderer one = Models[i];
            bool shown = one.enabled || (before != null && before.Hides(one));
            if (shown && !LivingParts.Has(living, one.transform) && MayBeJoined(one))
            {
                Models[kept++] = one;
            }
        }

        Models.RemoveRange(kept, Models.Count - kept);
        if (RuleLog.Due("PieceParts.FindModels", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.FindModels", RuleLog.DetailSeconds, $"PieceParts.FindModels: {piece.name}, " +
                                                                          $"{kept} model(s)");
        }
    }

    private static bool MayBeJoined(MeshRenderer part)
    {
        part.GetSharedMaterials(Now);
        Matrix4x4 at = part.transform.localToWorldMatrix;
        Vector3 scale = part.transform.lossyScale;
        bool joined = TextureShift.IsAll(part, out Vector2 shift) &&
                      (shift == Vector2.zero || Now.TrueForAll(StaysPlain)) &&
                      part.additionalVertexStreams == null && at.determinant > 0f &&
                      Mathf.Min(scale.x, scale.y, scale.z) > LeastScale &&
                      part.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null &&
                      Now.TrueForAll(Fits);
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
        bool result = false;
        if (material != null && !Joined.TryGetValue(material, out result))
        {
            result = Shaders.Contains(material.shader.name) &&
                     material.renderQueue <= (int)RenderQueue.GeometryLast &&
                     (!material.HasProperty(OwnPlace) || material.GetFloat(OwnPlace) <= 0f);
            Joined[material] = result;
        }

        return RuleLog.Decision("PieceParts.IsPieceMaterial", result);
    }

    /// <summary>
    ///     Is its shadow the same as that of any other solid material? Not with holes, with a thin sheet that is seen
    ///     from both sides, or when the shader moves the corners.
    /// </summary>
    internal static bool IsSolid(Material material)
    {
        if (!Solid.TryGetValue(material, out bool result))
        {
            result = !material.IsKeywordEnabled(Holes) && !material.IsKeywordEnabled(Moves) &&
                     (material.HasProperty(Sides)
                         ? Mathf.Approximately(material.GetFloat(Sides), BackHidden)
                         : material.shader.name == PlainShader);
            Solid[material] = result;
        }

        return RuleLog.Decision("PieceParts.IsSolid", result);
    }

    private static List<Part> Shown(WearNTear piece, float tangent, float distance)
    {
        Seen.Clear();
        Shading.Clear();
        Steps.Clear();
        foreach (MeshRenderer one in Models)
        {
            Seen.Add(one);
            Shading.Add(one);
        }

        piece.GetComponentsInChildren(false, Choosers);
        foreach (LODGroup group in Choosers)
        {
            ChooseStep(group, tangent, distance);
        }

        var parts = new List<Part>(Models.Count);
        foreach (MeshRenderer one in Models)
        {
            Part part = Spare.Count > 0 ? Spare.Pop() : new Part();
            part.Renderer = one;
            part.Drawn = Seen.Contains(one);
            part.Shades = Shading.Contains(one);
            part.Mesh = one.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            part.Materials = MaterialsOf(one, part.Materials);
            part.At = one.transform.localToWorldMatrix;
            part.Shift = TextureShift.IsAll(one, out Vector2 shift) ? shift : Vector2.zero;
            parts.Add(part);
        }

        if (RuleLog.Due("PieceParts.Shown", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.Shown", RuleLog.DetailSeconds, $"PieceParts.Shown: {piece.name}, {Seen.Count} " +
                                                                     $"of {Models.Count} drawn");
        }

        return parts;
    }

    // which models of a chooser are drawn from this distance, and which ones throw the shadow
    private static void ChooseStep(LODGroup group, float tangent, float distance)
    {
        LOD[] steps = group.GetLODs();
        Steps.Add(steps);
        float size = group.size * group.transform.lossyScale.y;
        int step = CellRules.DetailStep(size, distance, tangent, QualitySettings.lodBias,
            Array.ConvertAll(steps, one => one.screenRelativeTransitionHeight));
        int shade = ShadowSteps.Of(steps, step, Models);
        foreach (MeshRenderer one in Models)
        {
            if (IsOfAnotherStep(steps, step, one))
            {
                Seen.Remove(one);
            }

            if (IsOfAnotherStep(steps, shade, one))
            {
                Shading.Remove(one);
            }
        }

        if (RuleLog.Due("PieceParts.ChooseStep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceParts.ChooseStep", RuleLog.DetailSeconds, $"PieceParts.ChooseStep: {step}, {shade}");
        }
    }

    // most models have one material, so the list of the part before nearly always fits
    private static Material[] MaterialsOf(MeshRenderer one, Material[] before)
    {
        one.GetSharedMaterials(Now);
        Material[] result = before != null && before.Length == Now.Count ? before : new Material[Now.Count];
        Now.CopyTo(result);
        return RuleLog.Decision("PieceParts.MaterialsOf", result);
    }

    // a model that belongs to no step at all is always drawn
    private static bool IsOfAnotherStep(LOD[] steps, int step, Renderer one)
    {
        bool here = false;
        bool other = false;
        for (int i = 0; i < steps.Length; i++)
        {
            bool has = Array.IndexOf(steps[i].renderers, one) >= 0;
            here |= has && i == step;
            other |= has;
        }

        return RuleLog.Decision("PieceParts.IsOfAnotherStep", other && !here);
    }

    private static bool IsOnlyOfThese(LOD step)
    {
        return RuleLog.Decision("PieceParts.IsOnlyOfThese", Array.TrueForAll(step.renderers, OneOfThese));
    }

    private static bool IsOneOfThese(Renderer one)
    {
        return RuleLog.Decision("PieceParts.IsOneOfThese",
            one == null || (one is MeshRenderer model && Models.Contains(model)));
    }

    /// <summary>One model of a piece.</summary>
    internal sealed class Part
    {
        internal MeshRenderer Renderer { get; set; }

        /// <summary>The model of the kind, for a piece that is only known by its record; otherwise null.</summary>
        internal MeshRenderer Kind { get; set; }

        /// <summary>False for a model the game shows only at another distance.</summary>
        internal bool Drawn { get; set; }

        /// <summary>Is the shadow made of this one? Mostly it is a simpler model than the drawn one.</summary>
        internal bool Shades { get; set; }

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
