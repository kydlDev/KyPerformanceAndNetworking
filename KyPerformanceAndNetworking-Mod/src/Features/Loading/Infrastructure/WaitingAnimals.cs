// WaitingAnimals.cs - Animals near the player come behind the loading screen, never late (D-028, STR-29).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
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
    private static readonly FloorsNeeded Floors = new();
    private static readonly HashSet<ZDO> Now = new(new SameRecord());

    /// <summary>Is told every record that waits for its object, after its distance is known.</summary>
    internal static void Look(ZDO record, ViewOrder order)
    {
        bool near = record.m_tempSortValue <= ArrivalRules.Near * ArrivalRules.Near && IsAnimal(record.GetPrefab());
        if (near)
        {
            Vector3 at = record.GetPosition();
            Waiting.Add(record);

            // behind a loading screen only the floors under it come first, see Lift
            if (!SpareTime.Loading)
            {
                order.Hurry((at.x, at.z), at.y > AwakeInsides.InsideFrom);
            }
        }

        if (RuleLog.Due("WaitingAnimals.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaitingAnimals.Look", RuleLog.DetailSeconds, $"WaitingAnimals.Look: near animal={near}, " +
                                                                        $"{Waiting.Count} wait");
        }
    }

    /// <summary>Does every animal near the player stand there?</summary>
    /// <param name="reach">So far around him everything is known, in metres.</param>
    internal static bool AllThere(float reach)
    {
        Waiting.RemoveAll(record => record.Created || !record.IsValid());
        return RuleLog.Decision("WaitingAnimals.AllThere", !Waiting.Exists(one => IsWithin(one, reach)));
    }

    /// <summary>
    ///     The animals near the player and the floors under them come before everything else, floors first.
    /// </summary>
    /// <param name="book">What waits.</param>
    /// <param name="front">What is created next, in this order.</param>
    /// <param name="reach">So far around him everything is known, in metres.</param>
    internal static void Lift(WaitBook<ZDO> book, List<ZDO> front, float reach)
    {
        Floors.Clear();
        Now.Clear();
        foreach (ZDO animal in Waiting.Where(one => !one.Created && one.IsValid() && IsWithin(one, reach)))
        {
            Vector3 at = animal.GetPosition();
            Floors.Add(at.x, at.z);
            Now.Add(animal);
        }

        var lifted = new List<ZDO>();
        if (Now.Count > 0)
        {
            Move(book, front, IsFloor, lifted);
            Move(book, front, Now.Contains, lifted);
            front.InsertRange(0, lifted);
        }

        ModLog.Verbose($"WaitingAnimals.Lift: {Now.Count} animal(s) within {reach:0} m, {lifted.Count} object(s)");
    }

    private static void Move(WaitBook<ZDO> book, List<ZDO> front, Predicate<ZDO> wanted, List<ZDO> into)
    {
        into.AddRange(front.FindAll(wanted));
        front.RemoveAll(wanted);
        int behind = book.Lift(wanted, into);
        ModLog.Verbose($"WaitingAnimals.Move: {behind} from the book, {into.Count} in all");
    }

    private static bool IsFloor(ZDO record)
    {
        Vector3 at = record.GetPosition();
        return RuleLog.Decision("WaitingAnimals.IsFloor",
            record.Type == ZDO.ObjectType.Solid && Floors.Needs(at.x, at.z));
    }

    private static bool IsWithin(ZDO record, float reach)
    {
        return RuleLog.Decision("WaitingAnimals.IsWithin", record.m_tempSortValue <= reach * reach);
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
