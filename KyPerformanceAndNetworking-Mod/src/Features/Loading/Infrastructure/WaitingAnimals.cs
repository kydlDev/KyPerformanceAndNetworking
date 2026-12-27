// WaitingAnimals.cs - Animals near the player come behind the loading screen, never late (D-028, STR-29).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Animals near the player come behind the loading screen, never late (D-028, STR-29). In a base of 100,000 pieces
///     the screen goes away when the nearest rings stand there; the last animal within 64 m came twelve seconds later
///     (2026-12-27). Here their cells come first, floors before animals, and the screen waits for them.
/// </summary>
internal static class WaitingAnimals
{
    // kydl:read-only-observer: it only looks which records are animals; the game creates and moves them a mod can
    // register its kinds late, so only a kind that was found is remembered
    private static readonly Dictionary<int, bool> Kinds = new();
    private static readonly List<ZDO> Waiting = new();

    /// <summary>Is told every record that waits for its object, after its distance is known.</summary>
    internal static void Look(ZDO record, ViewOrder order)
    {
        bool near = record.m_tempSortValue <= ArrivalRules.Near * ArrivalRules.Near && IsAnimal(record.GetPrefab());
        if (near)
        {
            Vector3 at = record.GetPosition();
            Waiting.Add(record);
            order.Hurry((at.x, at.z), at.y > AwakeInsides.InsideFrom);
        }

        if (RuleLog.Due("WaitingAnimals.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaitingAnimals.Look", RuleLog.DetailSeconds, $"WaitingAnimals.Look: near animal={near}, " +
                                                                        $"{Waiting.Count} wait");
        }
    }

    /// <summary>Does every animal near the player stand there?</summary>
    internal static bool AllThere()
    {
        Waiting.RemoveAll(record => record.Created || !record.IsValid());
        return RuleLog.Decision("WaitingAnimals.AllThere", Waiting.Count == 0);
    }

    internal static void Clear()
    {
        if (RuleLog.Due("WaitingAnimals.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaitingAnimals.Clear", RuleLog.DetailSeconds, $"WaitingAnimals.Clear: {Waiting.Count} " +
                                                                         $"waited");
        }

        Waiting.Clear();
    }

    private static bool IsAnimal(int kind)
    {
        if (!Kinds.TryGetValue(kind, out bool animal))
        {
            GameObject template = ZNetScene.instance.GetPrefab(kind);
            animal = template != null && template.GetComponent<Character>() != null;
            if (template != null)
            {
                Kinds[kind] = animal;
            }
        }

        return RuleLog.Decision("WaitingAnimals.IsAnimal", animal);
    }
}
