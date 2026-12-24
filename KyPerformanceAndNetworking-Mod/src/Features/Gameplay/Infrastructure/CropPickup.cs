// CropPickup.cs - Puts what a player harvests straight into his inventory (OPT-05).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Puts what a player harvests straight into his inventory (OPT-05). Only in an area his own PC takes care of: the
///     PC that takes care of a crop decides that it is picked, so nothing can be picked twice.
/// </summary>
internal static class CropPickup
{
    private static bool _own;

    /// <summary>A crop is being picked: is it the harvest of this PC's player?</summary>
    internal static void Begin(Pickable crop, long picker)
    {
        _own = HarvestRules.IsOwnHarvest(crop.m_harvestable, picker, ZNet.GetUID()) && Player.m_localPlayer != null &&
               ServerChoice.Allows;
        ModLog.Verbose($"CropPickup.Begin: {crop.name}, crop={crop.m_harvestable}, own={_own}");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"CropPickup.Forget: own was {_own}");
        _own = false;
    }

    /// <summary>Expected outcome: true when all of it is in the inventory; false = it falls to the ground.</summary>
    internal static bool Take(GameObject prefab, int amount)
    {
        bool taken = false;
        ItemDrop item = _own ? prefab.GetComponent<ItemDrop>() : null;
        if (item != null && !item.m_itemData.m_shared.m_questItem && amount <= item.m_itemData.m_shared.m_maxStackSize)
        {
            taken = Add(Player.m_localPlayer, prefab, item.m_itemData.Clone(), amount);
        }

        if (_own)
        {
            GameplayFeature.Harvest.Counter.Count(taken);
        }

        ModLog.Verbose($"CropPickup.Take: {amount} {prefab.name}, own={_own}, returns {taken}");
        return taken;
    }

    // the same steps as when the player picks an item up from the ground
    private static bool Add(Player player, GameObject prefab, ItemDrop.ItemData item, int amount)
    {
        item.m_dropPrefab = prefab;
        item.m_stack = amount;
        item.m_worldLevel = (byte)Game.m_worldLevel;
        Inventory bag = player.GetInventory();
        bool added = HarvestRules.FitsInBag(bag.CanAddItem(item), bag.GetTotalWeight(), item.GetWeight(),
            player.GetMaxCarryWeight()) && bag.AddItem(item);
        if (added)
        {
            player.m_pickupEffects.Create(player.transform.position, Quaternion.identity, null, 1f, -1,
                player.GetZDOID());
            player.ShowPickupMessage(item, amount);
        }

        ModLog.Verbose($"CropPickup.Add: {amount} {prefab.name}, returns {added}");
        return added;
    }
}
