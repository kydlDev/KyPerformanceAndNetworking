// LostItems.cs - Puts an item that no station could take on the ground beside it (OWN-07).

using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Puts an item that no station could take on the ground beside it (OWN-07). It has already left the player's
///     inventory, and the game would lose it.
/// </summary>
internal static class LostItems
{
    /// <summary>
    ///     The item inside a message to a station. Expected outcome: true when it lies on the ground now.
    /// </summary>
    internal static bool Return(ZRoutedRpc.RoutedRPCData message)
    {
        ZDO station = ZDOMan.instance.GetZDO(message.m_targetZDO);
        GameObject model = station == null ? null : ZNetScene.instance.GetPrefab(station.GetPrefab());
        GameObject item = model == null ? null : ItemOf(message, model);
        if (item != null)
        {
            Drop(item, station.GetPosition());
        }

        ModLog.Verbose($"LostItems.Return: station={(model == null ? "<none>" : model.name)}, returns {item != null}");
        return item != null;
    }

    /// <summary>One item, a little above a station.</summary>
    internal static void Drop(GameObject item, Vector3 station)
    {
        ItemDrop.ItemData data = item.GetComponent<ItemDrop>().m_itemData.Clone();
        data.m_dropPrefab = item;
        data.m_worldLevel = (byte)Game.m_worldLevel;
        ItemDrop.DropItem(data, 1, station + Vector3.up, Quaternion.identity);
        ModLog.Info($"A station could not take {item.name}: it lies beside the station now");
    }

    private static GameObject ItemOf(ZRoutedRpc.RoutedRPCData message, GameObject station)
    {
        ZPackage content = message.m_parameters;
        content.SetPos(0);
        GameObject item;
        if (message.m_methodHash == "RPC_AddFuel".GetStableHashCode())
        {
            item = FuelOf(station);
        }
        else if (station.GetComponent<Fermenter>() != null)
        {
            item = ObjectDB.instance.GetItemPrefab(content.ReadInt());
        }
        else
        {
            item = ObjectDB.instance.GetItemPrefab(content.ReadString());
        }

        ModLog.Verbose($"LostItems.ItemOf: {station.name}, returns {(item == null ? "<none>" : item.name)}");
        return item;
    }

    private static GameObject FuelOf(GameObject station)
    {
        ItemDrop fuel = null;
        if (station.TryGetComponent(out Smelter smelter))
        {
            fuel = smelter.m_fuelItem;
        }
        else if (station.TryGetComponent(out CookingStation oven))
        {
            fuel = oven.m_fuelItem;
        }
        else if (station.TryGetComponent(out Fireplace fire))
        {
            fuel = fire.m_fuelItem;
        }
        else if (station.TryGetComponent(out ShieldGenerator shield) && shield.m_fuelItems.Count > 0)
        {
            fuel = shield.m_fuelItems[0];
        }
        else
        {
            // a station of another mod: what it burns is not known
        }

        ModLog.Verbose($"LostItems.FuelOf: {station.name}, returns {(fuel == null ? "<none>" : fuel.name)}");
        return fuel == null ? null : fuel.gameObject;
    }
}
