// PieceKinds.cs - Which kinds of pieces never change (REN-01).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Which kinds of pieces never change (REN-01).</summary>
internal static class PieceKinds
{
    // a tool of the game's makers that was left on walls, floors and roofs; it does nothing in the game
    private const string LeftOverTool = "SimpleMeshCombine";

    private static readonly Type[] KnownTypes =
    {
        typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(Piece), typeof(WearNTear), typeof(ZNetView),
        typeof(LODGroup), typeof(ParticleSystem), typeof(ParticleSystemRenderer), typeof(MaterialManNotifier),
        typeof(RandomPieceRotation), typeof(RandomMaterialValues)
    };

    private static readonly AccessTools.FieldRef<WearNTear, ZNetView> ViewOf =
        AccessTools.FieldRefAccess<WearNTear, ZNetView>("m_nview");

    private static readonly Dictionary<int, bool> Plain = new();
    private static readonly Dictionary<int, bool> Still = new();
    private static readonly List<Component> Found = new();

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
            RuleLog.Verbose($"PieceKinds.IsPlain: {piece.name} is plain={plain}");
        }

        if (RuleLog.Due("PieceKinds.IsPlain.Known", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceKinds.IsPlain.Known", RuleLog.DetailSeconds, $"PieceKinds.IsPlain.Known: " +
                                                                             $"{piece.name}, returns {plain}");
        }

        return plain;
    }

    /// <summary>Furniture and the like that never changes?</summary>
    internal static bool IsStill(WearNTear piece)
    {
        int kind = KindOf(piece);
        if (!Still.TryGetValue(kind, out bool still))
        {
            Still[kind] = still = LivingParts.StandsStill(piece.gameObject);
        }

        return RuleLog.Decision("PieceKinds.IsStill", still);
    }

    internal static bool IsKnown(Component part)
    {
        bool result = part is Collider || (part != null && (KnownTypes.Contains(part.GetType()) ||
                                                            part.GetType().Name == LeftOverTool));
        return RuleLog.Decision("PieceKinds.IsKnown", result);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"PieceKinds.Forget: {Plain.Count} kind(s)");
        Plain.Clear();
        Still.Clear();
        LivingParts.Forget();
        Found.Clear();
    }

    // the record knows the kind as a number; a name would be a new text each time
    private static int KindOf(WearNTear piece)
    {
        ZNetView view = ViewOf(piece);
        ZDO record = view != null ? view.GetZDO() : null;
        return RuleLog.Decision("PieceKinds.KindOf",
            record?.GetPrefab() ?? Utils.GetPrefabName(piece.gameObject).GetStableHashCode());
    }
}
