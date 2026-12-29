// ThingKinds.cs - What each prefab is good for when the server runs a creature near it (OWN-13).

// kydl:read-only-observer - it only looks at the models of creatures.

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>What each prefab is good for when the server runs a creature near it (OWN-13).</summary>
internal static class ThingKinds
{
    private static readonly Dictionary<int, ThingKind> Known = new();

    internal static ThingKind Of(int prefab)
    {
        if (!Known.TryGetValue(prefab, out ThingKind kind))
        {
            kind = Look(ZNetScene.instance.GetPrefab(prefab), prefab);
            Known[prefab] = kind;
        }

        return RuleLog.Decision("ThingKinds.Of", kind);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"ThingKinds.Forget: {Known.Count} kind(s)");
        Known.Clear();
    }

    private static bool IsWild(GameObject model)
    {
        return RuleLog.Decision("ThingKinds.IsWild",
            model.GetComponent<MonsterAI>() != null || model.GetComponent<AnimalAI>() != null);
    }

    private static bool IsInTheWay(GameObject model)
    {
        return RuleLog.Decision("ThingKinds.IsInTheWay", model.GetComponent<Rigidbody>() == null &&
                                                         model.GetComponentsInChildren<Collider>(true)
                                                             .Any(one => !one.isTrigger));
    }

    private static ThingKind Look(GameObject model, int prefab)
    {
        ThingKind kind = ThingKind.Nothing;
        if (model == null)
        {
            // a thing of a mod that the server does not have
        }
        else if (model.GetComponent<Character>() is { } creature)
        {
            kind = IsWild(model) && !creature.IsBoss() && !LeftAlone.Has(prefab) ? ThingKind.Creature : ThingKind.Being;
        }
        else if (model.GetComponent<TerrainComp>() != null || model.GetComponent<TerrainModifier>() != null)
        {
            kind = ThingKind.Land;
        }
        else if (IsInTheWay(model))
        {
            kind = ThingKind.Obstacle;
        }
        else
        {
            // items, ships, carts, effects and spawners stay with the players
        }

        RuleLog.Verbose($"ThingKinds.Look: {(model == null ? "unknown" : model.name)} is {kind}");
        return kind;
    }
}
