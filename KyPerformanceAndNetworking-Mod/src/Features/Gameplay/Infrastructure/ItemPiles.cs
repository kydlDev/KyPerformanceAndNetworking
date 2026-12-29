// ItemPiles.cs - Equal items that lie together on the ground become one stack (SIM-19). Off by default.

using System;
using System.Linq;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Equal items that lie together on the ground become one stack (SIM-19). The game does that only with more than
///     200 items around, and does not look at what other mods wrote on them.
/// </summary>
internal static class ItemPiles
{
    private static readonly Collider[] Found = new Collider[64];

    private static readonly Action<ItemDrop> Store =
        AccessTools.MethodDelegate<Action<ItemDrop>>(AccessTools.Method(typeof(ItemDrop), "Save", Type.EmptyTypes));

    internal static void Gather(ItemDrop item)
    {
        int merged = 0;
        ZNetView view = item.GetComponent<ZNetView>();
        if (IsLoose(item, view))
        {
            int count = Physics.OverlapSphereNonAlloc(item.transform.position, PileRules.Reach, Found,
                LayerMask.GetMask("item"));
            foreach (ItemDrop other in Found.Take(count).Where(one => one.attachedRigidbody != null)
                         .Select(one => one.attachedRigidbody.GetComponent<ItemDrop>()).Distinct().ToList())
            {
                merged += other != null && other != item && Merge(item, view.GetZDO(), other) ? 1 : 0;
            }
        }

        if (merged > 0)
        {
            Store(item);
        }

        GameplayFeature.Piles.Counter.Count(merged > 0);
        if (RuleLog.Due("ItemPiles.Gather", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ItemPiles.Gather", RuleLog.DetailSeconds, $"ItemPiles.Gather: {item.name}, {merged} merged");
        }
    }

    private static bool Merge(ItemDrop item, ZDO record, ItemDrop other)
    {
        ItemDrop.ItemData here = item.m_itemData;
        ItemDrop.ItemData there = other.m_itemData;
        ZNetView view = other.GetComponent<ZNetView>();
        bool merges = IsLoose(other, view) && IsSame(here, there) &&
                      PileRules.Fits(here.m_stack, there.m_stack, here.m_shared.m_maxStackSize);
        if (merges)
        {
            // the pile disappears when the younger of the two would have
            long born = Math.Max(record.GetLong(ZDOVars.s_spawnTime),
                view.GetZDO().GetLong(ZDOVars.s_spawnTime));
            record.Set(ZDOVars.s_spawnTime, born);
            here.m_stack += there.m_stack;
            there.m_stack = 0;
            view.Destroy();
        }

        if (RuleLog.Due("ItemPiles.Merge", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ItemPiles.Merge", RuleLog.DetailSeconds, $"ItemPiles.Merge: {other.name}, returns " +
                                                                    $"{merges}, now {here.m_stack}");
        }

        return merges;
    }

    // lies on the ground, and this PC takes care of it
    private static bool IsLoose(ItemDrop item, ZNetView view)
    {
        bool ours = view != null && view.IsValid() && view.IsOwner();
        bool result = ours && item.m_itemData.m_stack > 0 && item.m_itemData.m_shared.m_autoStack && !item.IsPiece();
        return RuleLog.Decision("ItemPiles.IsLoose", result);
    }

    private static bool IsSame(ItemDrop.ItemData here, ItemDrop.ItemData there)
    {
        bool result = here.m_shared.m_name == there.m_shared.m_name && here.m_quality == there.m_quality &&
                      here.m_variant == there.m_variant && here.m_worldLevel == there.m_worldLevel;
        result = result && here.m_cheated == there.m_cheated && here.m_crafterID == there.m_crafterID &&
                 here.m_dropPrefab == there.m_dropPrefab;
        result = result && Exactly.Same(here.m_durability, there.m_durability) &&
                 PileRules.SameNotes(here.m_customData, there.m_customData);
        return RuleLog.Decision("ItemPiles.IsSame", result);
    }
}
