// RecordKinds.cs - What does a record become, seen from the floor it stands on? (REN-36)

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>What does a record become, seen from the floor it stands on (REN-36)?</summary>
internal static class RecordKinds
{
    private static readonly Dictionary<int, Kind> Known = new();

    internal enum Kind
    {
        /// <summary>A chest, a lamp, a door, a tree, the ground: nothing falls when the floor is only a mesh.</summary>
        Stands,

        /// <summary>A wall, a floor, a beam or a roof: a mesh shows all of it.</summary>
        Piece,

        /// <summary>An item: it lies still, so it can wait until the floor is real.</summary>
        Item,

        /// <summary>An animal, a cart, a ship: it needs what it stands on.</summary>
        Moves
    }

    internal static Kind Of(int prefab)
    {
        if (!Known.TryGetValue(prefab, out Kind kind))
        {
            GameObject template = ZNetScene.instance.GetPrefab(prefab);
            kind = template == null ? Kind.Stands : Look(template, prefab);
            if (template != null)
            {
                Known[prefab] = kind;
            }
        }

        return RuleLog.Decision("RecordKinds.Of", kind);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RecordKinds.Forget: {Known.Count} kind(s)");
        Known.Clear();
    }

    private static Kind Look(GameObject template, int prefab)
    {
        Kind kind = Kind.Stands;
        if (RecordParts.LookOf(prefab) != null)
        {
            kind = Kind.Piece;
        }
        else if (template.GetComponent<ItemDrop>() != null)
        {
            kind = Kind.Item;
        }
        else if (template.TryGetComponent(out Rigidbody body) && !body.isKinematic)
        {
            kind = Kind.Moves;
        }
        else
        {
            // it stands where it stands
        }

        ModLog.Verbose($"RecordKinds.Look: {template.name}, returns {kind}");
        return kind;
    }
}
