// PieceBoxes.cs - The boxes with which the game asks what a piece touches (SIM-01).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>The boxes with which the game asks what a piece touches (SIM-01).</summary>
internal static class PieceBoxes
{
    private static readonly FieldInfo Bounds = AccessTools.Field(typeof(WearNTear), "m_bounds");
    private static readonly Type Bound = AccessTools.Inner(typeof(WearNTear), "BoundData");
    private static readonly FieldInfo Place = AccessTools.Field(Bound, "m_pos");
    private static readonly FieldInfo Turn = AccessTools.Field(Bound, "m_rot");
    private static readonly FieldInfo Half = AccessTools.Field(Bound, "m_size");
    private static int _mask;

    /// <summary>The layers of the game's check.</summary>
    internal static int Mask
    {
        get
        {
            _mask = _mask != 0
                ? _mask
                : LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
            if (RuleLog.Due("PieceBoxes.Mask", RuleLog.DetailSeconds))
            {
                RuleLog.Every("PieceBoxes.Mask", RuleLog.DetailSeconds, $"PieceBoxes.Mask: returns {_mask}");
            }

            return _mask;
        }
    }

    /// <summary>Expected outcome: nothing for a piece that the game has not checked yet.</summary>
    internal static IEnumerable<(Vector3 At, Vector3 Half, Quaternion Turn)> Of(WearNTear piece)
    {
        if (RuleLog.Due("PieceBoxes.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceBoxes.Of", RuleLog.DetailSeconds, $"PieceBoxes.Of: boxes of {piece.name}");
        }

        return ((IEnumerable)Bounds.GetValue(piece) ?? Enumerable.Empty<object>()).Cast<object>().Select(bound =>
            ((Vector3)Place.GetValue(bound), (Vector3)Half.GetValue(bound), (Quaternion)Turn.GetValue(bound)));
    }
}
