// PieceReach.cs - How far does a building piece reach from its middle? Asked once for each kind (SIM-27).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>How far does a building piece reach from its middle (SIM-27)? Asked once for each kind.</summary>
internal static class PieceReach
{
    private const float Unknown = 4f;
    private static readonly Dictionary<string, float> Known = new();

    /// <summary>Expected outcome: metres to the farthest corner of the boxes the game asks physics with.</summary>
    internal static float Of(WearNTear piece)
    {
        string kind = Utils.GetPrefabName(piece.gameObject);
        if (!Known.TryGetValue(kind, out float reach))
        {
            Vector3 place = piece.transform.position;
            float[] boxes = PieceBoxes.Of(piece).Select(box => Vector3.Distance(box.At, place) + box.Half.magnitude)
                .ToArray();
            reach = boxes.Length > 0 ? boxes.Max() : Unknown;

            // a piece without boxes was not checked yet: ask again next time
            if (boxes.Length > 0)
            {
                Known[kind] = reach;
            }

            ModLog.Verbose($"PieceReach.Of: {kind}, {boxes.Length} box(es), {reach:0.0}m");
        }

        if (RuleLog.Due("PieceReach.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceReach.Of", RuleLog.DetailSeconds, $"PieceReach.Of: {kind}, returns {reach:0.0}m");
        }

        return reach;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PieceReach.Forget: {Known.Count} kind(s)");
        Known.Clear();
    }
}
