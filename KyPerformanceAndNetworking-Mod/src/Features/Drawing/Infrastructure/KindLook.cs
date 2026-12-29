// KindLook.cs - All models of a kind of building piece, read once from the game's own template (REN-36).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     All models of a kind of building piece, read once from the game's own template (REN-36). Only for walls, floors,
///     beams and roofs of which every part can be told from the record; all others wait for the real piece.
/// </summary>
internal sealed class KindLook
{
    private const string MovedTexture = "_UVOffset";
    private const float LeastScale = 0.01f;

    private static readonly int[] AllLooks = { WearStep.New, WearStep.Worn, WearStep.Broken };

    internal List<KindPart> Parts { get; } = new();

    /// <summary>Which of the three looks can be told from the record: new, worn, broken?</summary>
    internal bool[] Told { get; } = { true, true, true };

    /// <summary>What cannot be told, for the comparison.</summary>
    internal string Open { get; private set; } = "";

    internal WearNTear Wear { get; private set; }

    internal ZNetView View { get; private set; }

    /// <summary>Expected outcome: null when the record does not say everything about its look.</summary>
    internal static KindLook Of(GameObject template)
    {
        var look = new KindLook { Wear = template.GetComponent<WearNTear>(), View = template.GetComponent<ZNetView>() };
        bool told = look.Wear != null && look.View != null && PieceKinds.IsPlain(look.Wear);
        if (told)
        {
            look.AddAll(template.GetComponentsInChildren<MeshRenderer>(true));
        }

        told = told && look.Parts.Count > 0 && look.Told.Contains(true);
        ModLog.Verbose($"KindLook.Of: {template.name}, {look.Parts.Count} model(s), told={told}");
        return told ? look : null;
    }

    private void AddAll(MeshRenderer[] models)
    {
        foreach (MeshRenderer model in models.Where(one => one.enabled && !IsWeather(one.transform)))
        {
            bool[] looks = AllLooks.Select(step => IsSeen(model.transform, step)).ToArray();
            if (looks.Contains(true) && !Add(model, looks))
            {
                Refuse(model, looks);
            }
        }

        ModLog.Verbose($"KindLook.AddAll: {Wear.name}, {Parts.Count} of {models.Length} model(s)");
    }

    // one model that nobody can tell makes only those looks unknown in which it is seen
    private void Refuse(MeshRenderer model, bool[] looks)
    {
        for (int step = 0; step < looks.Length; step++)
        {
            Told[step] = Told[step] && !looks[step];
        }

        string materials = string.Join("+", model.sharedMaterials.Select(one =>
            one == null ? "none" : $"{one.name}/{one.shader.name}/{one.renderQueue}"));
        Open += $"{model.name} ({materials}) in {string.Join("", looks.Select(one => one ? "x" : "-"))}; ";
        ModLog.Verbose($"KindLook.Refuse: {Wear.name}, {Open}");
    }

    // what rain and snow add is not there in dry weather
    private bool IsWeather(Transform part)
    {
        bool weather = new[] { Wear.m_wet, Thing(Wear.m_snow), Thing(Wear.m_snowWorn), Thing(Wear.m_snowBroken) }
            .Any(one => one != null && part.IsChildOf(one.transform));
        return RuleLog.Decision("KindLook.IsWeather", weather);
    }

    private static GameObject Thing(MeshRenderer model)
    {
        return RuleLog.Decision("KindLook.Thing", model != null ? model.gameObject : null);
    }

    // new, worn and broken are three things of which the game switches one on; everything else is as in the template
    private bool IsSeen(Transform part, int step)
    {
        GameObject[] three = { Wear.m_new, Wear.m_worn, Wear.m_broken };
        bool seen = true;
        for (Transform at = part; seen && at != null && at != Wear.transform; at = at.parent)
        {
            bool isOne = three.Any(one => one != null && one == at.gameObject);
            seen = isOne ? three[step] == at.gameObject : at.gameObject.activeSelf;
        }

        return RuleLog.Decision("KindLook.IsSeen", seen);
    }

    // at most one that turns it and one that moves its picture, and none that turns the whole piece
    private bool CanTell(Material[] materials, RandomPieceRotation[] turns, RandomMaterialValues[] moved)
    {
        bool can = turns.Length < 2 && moved.Length < 2 && materials.Length > 0 &&
                   materials.All(PieceMaterials.IsPieceMaterial);
        can = can && turns.All(one => one.transform != Wear.transform) &&
              moved.All(one => OnlyMoves(one) && materials.All(TextureShift.IsPlain));
        return RuleLog.Decision("KindLook.CanTell", can);
    }

    private bool Add(MeshRenderer model, bool[] looks)
    {
        Mesh mesh = model.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        Material[] materials = model.sharedMaterials;
        RandomPieceRotation[] turns = model.GetComponentsInParent<RandomPieceRotation>(true);
        RandomMaterialValues[] moved = model.GetComponentsInParent<RandomMaterialValues>(true);
        bool can = mesh != null && model.additionalVertexStreams == null && CanTell(materials, turns, moved);
        if (can)
        {
            Transform to = turns.Length > 0 ? turns[0].transform : model.transform;
            var part = new KindPart
            {
                Mesh = mesh,
                Materials = materials,
                Model = model,
                Looks = looks,
                Turn = turns.FirstOrDefault(),
                Moved = moved.FirstOrDefault(),
                Before = turns.Length > 0 ? Way(to.parent) * Matrix4x4.Translate(to.localPosition) : Way(to),
                TurnScale = to.localScale,
                After = to.worldToLocalMatrix * model.transform.localToWorldMatrix
            };
            Vector3 scale = model.transform.lossyScale;
            can = part.Before.determinant > 0f && Mathf.Min(scale.x, scale.y, scale.z) > LeastScale;
            Choose(part);
            Parts.Add(part);
        }

        if (RuleLog.Due("KindLook.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindLook.Add", RuleLog.DetailSeconds, $"KindLook.Add: {model.name}, can={can}");
        }

        return can;
    }

    // from the piece itself to one of its parts; the size and place of the template do not count
    private Matrix4x4 Way(Transform part)
    {
        if (RuleLog.Due("KindLook.Way", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindLook.Way", RuleLog.DetailSeconds, $"KindLook.Way: to {part.name}");
        }

        return Wear.transform.worldToLocalMatrix * part.localToWorldMatrix;
    }

    private void Choose(KindPart part)
    {
        foreach (LODGroup group in Wear.GetComponentsInChildren<LODGroup>(true))
        {
            LOD[] steps = group.GetLODs();
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i].renderers.Contains(part.Model))
                {
                    part.Group = group;
                    part.Steps.Add(i);
                }
            }
        }

        if (RuleLog.Due("KindLook.Choose", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindLook.Choose", RuleLog.DetailSeconds, $"KindLook.Choose: {part.Steps.Count} step(s)");
        }
    }

    // one value, the place of the texture; colours by chance would need a material for each piece
    private static bool OnlyMoves(RandomMaterialValues values)
    {
        bool only = values.m_vectorProperties.Count == 1 && values.m_vectorProperties[0].m_propertyNames.Count == 1 &&
                    values.m_vectorProperties[0].m_propertyNames[0] == MovedTexture;
        return RuleLog.Decision("KindLook.OnlyMoves", only);
    }
}
