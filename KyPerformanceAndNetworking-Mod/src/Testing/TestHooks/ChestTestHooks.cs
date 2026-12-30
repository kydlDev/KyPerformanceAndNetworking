// ChestTestHooks.cs - the DrakesTestLab hooks that use a closed chest the way other mods do (FIX-33b).

using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks that use a closed chest the way other mods do (FIX-33b).</summary>
internal static class ChestTestHooks
{
    private const int Wood = 50;
    private const int Taken = 10;
    private const int Stocked = 5;

    private static Container Nearest()
    {
        Vector3 here = Player.m_localPlayer.transform.position;
        Container chest = Object.FindObjectsByType<Container>(FindObjectsSortMode.None)
            .OrderBy(one => (one.transform.position - here).sqrMagnitude).First();
        ModLog.Verbose($"ChestTestHooks.Nearest: {chest.name}");
        return chest;
    }

    /// The nearest chest holds 50 wood and nothing else. Returns the number of wood that is stored.
    [TestHook("KyPerformanceAndNetworking.chestFill")]
    private static int ChestFill()
    {
        Container chest = Nearest();
        chest.GetInventory().RemoveAll();
        chest.GetInventory().AddItem(ObjectDB.instance.GetItemPrefab("Wood"), Wood);
        return Stored(chest).CountItems("$item_wood");
    }

    /// In one frame another player takes 10 wood out of the stored chest, and then a mod here takes 10 without opening
    /// it. Returns the wood that is stored: 30 when both count, 40 when the first one is undone.
    [TestHook("KyPerformanceAndNetworking.chestBothTake")]
    private static int ChestBothTake()
    {
        Container chest = Nearest();
        Inventory other = Stored(chest);
        other.RemoveItem("$item_wood", Taken);
        Store(chest, other);
        chest.GetInventory().RemoveItem("$item_wood", Taken);
        return Stored(chest).CountItems("$item_wood");
    }

    /// In one frame another player puts 5 stones into the stored chest, and then a mod here puts in 5. Returns the
    /// stones that are stored: 10 when both count, 5 when the first one is undone.
    [TestHook("KyPerformanceAndNetworking.chestBothStock")]
    private static int ChestBothStock()
    {
        Container chest = Nearest();
        GameObject stone = ObjectDB.instance.GetItemPrefab("Stone");
        Inventory other = Stored(chest);
        other.AddItem(stone, Stocked);
        Store(chest, other);
        chest.GetInventory().AddItem(stone, Stocked);
        return Stored(chest).CountItems("$item_stone");
    }

    /// In one frame another player takes 10 wood out of the stored chest, and then the player here crafts something of
    /// wood with an empty bag, which only works with a mod that crafts from chests. Returns the wood that is stored, or
    /// -1 when it could not be crafted.
    [TestHook("KyPerformanceAndNetworking.chestBothCraft")]
    private static int ChestBothCraft(string prefab)
    {
        Container chest = Nearest();
        Recipe recipe = ObjectDB.instance.m_recipes.First(one => one.m_item != null && one.m_item.name == prefab);
        Player player = Player.m_localPlayer;
        int left = -1;
        if (player.HaveRequirements(recipe, false, 1))
        {
            Inventory other = Stored(chest);
            other.RemoveItem("$item_wood", Taken);
            Store(chest, other);
            player.ConsumeResources(recipe.m_resources, 1);
            left = Stored(chest).CountItems("$item_wood");
        }

        return left;
    }

    /// The wood in the stored chest, in the bag and on the ground together: nothing may be lost or doubled.
    [TestHook("KyPerformanceAndNetworking.chestAllWood")]
    private static int ChestAllWood()
    {
        return Stored(Nearest()).CountItems("$item_wood") + SceneTestHooks.ItemTotal("Wood");
    }

    /// How often a chest was stored on old content since the world was opened.
    [TestHook("KyPerformanceAndNetworking.chestOverwritten")]
    private static int ChestOverwritten()
    {
        return ClosedChests.Overwritten;
    }

    // what every other PC would read
    private static Inventory Stored(Container chest)
    {
        var stored = new Inventory(chest.m_name, null, chest.m_width, chest.m_height);
        stored.Load(new ZPackage(Record(chest).GetByteArray(ZDOVars.s_items)));
        ModLog.Verbose($"ChestTestHooks.Stored: {stored.NrOfItems()} stack(s)");
        return stored;
    }

    private static void Store(Container chest, Inventory content)
    {
        var package = new ZPackage();
        content.Save(package);
        Record(chest).Set(ZDOVars.s_items, package.GetArray());
        ModLog.Verbose($"ChestTestHooks.Store: {content.NrOfItems()} stack(s)");
    }

    private static ZDO Record(Container chest)
    {
        ZDO record = chest.GetComponent<ZNetView>().GetZDO();
        ModLog.Verbose($"ChestTestHooks.Record: {record.m_uid}");
        return record;
    }
}
