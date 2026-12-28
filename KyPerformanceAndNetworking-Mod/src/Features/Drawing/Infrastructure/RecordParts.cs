// RecordParts.cs - What does a building piece look like, before it exists? (REN-36)

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     What does a building piece look like, before it exists (REN-36)? The server sends the record of a piece long
///     before this PC has made an object of it, and kind, place, size, health and a number for its texture are all in
///     it. So a far block of buildings can be drawn from the records alone.
/// </summary>
internal static class RecordParts
{
    private const string TextureNumber = "RandMatSeed";
    private const float SnowIsSeen = 0.25f;

    private static readonly Dictionary<int, KindLook> Known = new();

    /// <summary>Expected outcome: all its models; null when only the real piece can show it.</summary>
    /// <param name="record">The piece.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    /// <param name="distance">For a player so many metres away.</param>
    internal static List<PieceParts.Part> Of(ZDO record, float tangent, float distance)
    {
        KindLook look = LookOf(record.GetPrefab());
        int number = record.GetInt(TextureNumber, -1);
        int step = look == null ? WearStep.New : StepOf(record, look);
        bool told = IsTold(record);
        List<PieceParts.Part> parts = null;
        if (told)
        {
            List<MeshRenderer> models = look.Parts.Where(part => part.Looks[step]).Select(part => part.Model).ToList();
            Vector3 size = SizeOf(record, look);
            var root = Matrix4x4.TRS(record.GetPosition(), record.GetRotation(), size);
            parts = look.Parts.Where(part => part.Looks[step]).Select(part => new PieceParts.Part
            {
                Drawn = IsDrawn(part, look, size.y, tangent, distance, null),
                Shades = IsDrawn(part, look, size.y, tangent, distance, models),
                Mesh = part.Mesh,
                Kind = part.Model,
                Materials = part.Materials,
                At = part.At(root),
                Shift = part.Moved == null
                    ? Vector2.zero
                    : part.Moved.m_vectorProperties[0].GetValue(number)
            }).ToList();
        }

        if (RuleLog.Due("RecordParts.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordParts.Of", RuleLog.DetailSeconds, $"RecordParts.Of: {record.m_uid}, returns " +
                                                                   $"{parts?.Count ?? -1} model(s)");
        }

        return parts;
    }

    /// <summary>Does the record say everything about how this piece looks now?</summary>
    internal static bool IsTold(ZDO record)
    {
        KindLook look = LookOf(record.GetPrefab());
        bool told = look != null && look.Told[StepOf(record, look)] && OwnValues.KeepLook(record);
        told = told && (look.Wear.m_snow == null || record.GetFloat(ZDOVars.s_snow) <= SnowIsSeen);
        told = told && (record.GetInt(TextureNumber, -1) >= 0 || look.Parts.TrueForAll(part => part.Moved == null));
        return RuleLog.Decision("RecordParts.IsTold", told);
    }

    /// <summary>Why is this piece not told? Only for the comparison.</summary>
    internal static string WhyNot(ZDO record)
    {
        KindLook look = LookOf(record.GetPrefab());
        string why = "the texture has no number yet";
        if (look == null)
        {
            why = "nothing of the kind can be told";
        }
        else if (!look.Told[StepOf(record, look)])
        {
            why = $"look {StepOf(record, look)}: {look.Open}";
        }
        else if (!OwnValues.KeepLook(record))
        {
            why = "values of its own";
        }
        else if (look.Wear.m_snow != null && record.GetFloat(ZDOVars.s_snow) > SnowIsSeen)
        {
            why = "snow";
        }
        else
        {
            // the number is what is left
        }

        return RuleLog.Decision("RecordParts.WhyNot", why);
    }

    /// <summary>The numbers behind a look, for the comparison.</summary>
    internal static string Numbers(ZDO record)
    {
        KindLook look = LookOf(record.GetPrefab());
        string text = "no kind";
        if (look != null)
        {
            float usual = OwnValues.FullHealth(record, look.Wear.m_health);
            text = $"health {record.GetFloat(ZDOVars.s_health, usual)} of {usual}, look {StepOf(record, look)}";
        }

        return RuleLog.Decision("RecordParts.Numbers", text);
    }

    private static int StepOf(ZDO record, KindLook look)
    {
        float usual = OwnValues.FullHealth(record, look.Wear.m_health);
        float full = usual;
        full += Game.m_worldLevel > 0 ? Game.m_worldLevel * Game.instance.m_worldLevelPieceHPMultiplier * full : 0f;
        return RuleLog.Decision("RecordParts.StepOf",
            WearStep.Of(record.GetFloat(ZDOVars.s_health, usual), full));
    }

    internal static KindLook LookOf(int kind)
    {
        if (!Known.TryGetValue(kind, out KindLook look))
        {
            GameObject template = ZNetScene.instance.GetPrefab(kind);
            look = template != null ? KindLook.Of(template) : null;
            Known[kind] = look;
        }

        if (RuleLog.Due("RecordParts.LookOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordParts.LookOf", RuleLog.DetailSeconds, $"RecordParts.LookOf: {kind}, " +
                                                                       $"told={look != null}, {Known.Count} kind(s)");
        }

        return look;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RecordParts.Forget: {Known.Count} kind(s)");
        Known.Clear();
    }

    // as the game reads it when it makes the object
    private static Vector3 SizeOf(ZDO record, KindLook look)
    {
        Vector3 usual = look.Wear.transform.localScale;
        Vector3 size = usual;
        if (look.View.m_syncInitialScale)
        {
            Vector3 told = record.GetVec3(ZDOVars.s_scaleHash, Vector3.zero);
            size = told != Vector3.zero ? told : Vector3.one * record.GetFloat(ZDOVars.s_scaleScalarHash, usual.x);
        }

        return RuleLog.Decision("RecordParts.SizeOf", size);
    }

    // with the models of the piece: is the shadow made of this part?
    private static bool IsDrawn(KindPart part, KindLook look, float height, float tangent, float distance,
        List<MeshRenderer> shadowOf)
    {
        bool drawn = true;
        if (part.Group != null)
        {
            float inside = part.Group.transform.lossyScale.y / look.Wear.transform.lossyScale.y;
            LOD[] steps = part.Group.GetLODs();
            int step = CellRules.DetailStep(part.Group.size * inside * height, distance, tangent,
                QualitySettings.lodBias, steps.Select(one => one.screenRelativeTransitionHeight).ToArray());
            drawn = part.Steps.Contains(shadowOf == null ? step : ShadowSteps.Of(steps, step, shadowOf));
        }

        return RuleLog.Decision("RecordParts.IsDrawn", drawn);
    }
}
