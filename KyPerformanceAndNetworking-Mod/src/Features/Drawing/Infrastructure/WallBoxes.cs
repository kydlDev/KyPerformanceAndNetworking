// WallBoxes.cs - The closed boxes of a wall, floor or roof (REN-05).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The closed boxes of a wall, floor or roof (REN-05). They are the ones the player bumps into. A shape that is no
///     box, such as an arch, counts as open: its corners would hide what one can see.
/// </summary>
internal static class WallBoxes
{
    private static readonly List<BoxCollider> Found = new();

    internal static List<WallBox> Of(WearNTear piece)
    {
        var walls = new List<WallBox>();
        if (WallRules.Blocks(Utils.GetPrefabName(piece.gameObject)))
        {
            Found.Clear();
            piece.GetComponentsInChildren(false, Found);
            foreach (BoxCollider box in Found)
            {
                if (box.enabled && !box.isTrigger)
                {
                    walls.Add(Of(box));
                }
            }
        }

        if (RuleLog.Due("WallBoxes.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallBoxes.Of", RuleLog.DetailSeconds, $"WallBoxes.Of: {piece.name}, returns {walls.Count}");
        }

        return walls;
    }

    internal static Spot Of(Vector3 place)
    {
        var spot = new Spot(place.x, place.y, place.z);
        if (RuleLog.Due("WallBoxes.OfPlace", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallBoxes.OfPlace", RuleLog.DetailSeconds, $"WallBoxes.OfPlace: {place}");
        }

        return spot;
    }

    private static WallBox Of(BoxCollider box)
    {
        Transform at = box.transform;
        Vector3 half = Vector3.Scale(box.size, at.lossyScale) * 0.5f;
        var wall = new WallBox(Of(at.TransformPoint(box.center)), Of(at.right), Of(at.up), Of(at.forward),
            new Spot(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z)));
        if (RuleLog.Due("WallBoxes.OfBox", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallBoxes.OfBox", RuleLog.DetailSeconds, $"WallBoxes.OfBox: {box.name}, half {half}");
        }

        return wall;
    }
}
