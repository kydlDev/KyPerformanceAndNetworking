// BagRoom.cs - Walking over items asks only for what can be taken (OWN-08).

using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Walking over items asks only for what can be taken (OWN-08). The game asks the owner for everything on the
///     ground, again and again, also with a full bag, and takes it away from a player who has room.
/// </summary>
internal static class BagRoom
{
    /// <summary>Is the game collecting by itself right now? Not when the player presses the key.</summary>
    internal static bool Walking { get; set; }

    /// <summary>Expected outcome: true when the item may be asked for.</summary>
    internal static bool MayAsk(ItemDrop item)
    {
        Player player = Player.m_localPlayer;
        bool may = !Walking || player == null || Fits(player, item.m_itemData);
        NetworkingFeature.Belongings.Counter.Count(!may);
        if (RuleLog.Due("BagRoom.MayAsk", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BagRoom.MayAsk", RuleLog.DetailSeconds, $"BagRoom.MayAsk: {item.name}, returns {may}");
        }

        return may;
    }

    // the game's own two questions
    private static bool Fits(Player player, ItemDrop.ItemData item)
    {
        Inventory bag = player.GetInventory();
        bool fits = bag.CanAddItem(item) && item.GetWeight() + bag.GetTotalWeight() <= player.GetMaxCarryWeight();
        if (RuleLog.Due("BagRoom.Fits", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BagRoom.Fits", RuleLog.DetailSeconds, $"BagRoom.Fits: returns {fits}");
        }

        return fits;
    }
}
