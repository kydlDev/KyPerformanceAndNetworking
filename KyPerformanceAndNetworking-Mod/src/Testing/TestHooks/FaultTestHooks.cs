// FaultTestHooks.cs - the DrakesTestLab hooks that make a fault of the game on purpose and tell what comes of it.

// kydl:read-only-observer - the animals it makes are its own and are taken away in the same moment.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that make a fault of the game on purpose and tell what comes of it. With the fix off the
///     fault must be seen: when it is not, the game has mended it, and our fix is not needed any more.
/// </summary>
internal static class FaultTestHooks
{
    private const string Fault = "fault";
    private const string Good = "good";
    private const float Below = 4f;
    private const float AboveFloor = 0.3f;
    private const int FullStacks = 5;
    private const int Times = 5;

    private static readonly AccessTools.FieldRef<AudioMan, List<ZSFX>> Loops =
        AccessTools.FieldRefAccess<AudioMan, List<ZSFX>>("m_loopingSfx");

    private static readonly AccessTools.FieldRef<Procreation, Tameable> Tame =
        AccessTools.FieldRefAccess<Procreation, Tameable>("m_tameable");

    private static readonly Dictionary<string, Func<bool>> Faults = new()
    {
        ["broken health"] = BrokenHealth,
        ["missing effect"] = MissingEffect,
        ["breeds but cannot be tamed"] = BreedsUntamed,
        ["fire lit five times"] = LitFiveTimes,
        ["item below the ground"] = ItemBelow,
        ["chest with old content"] = OldContent
    };

    /// Makes one fault. Returns "fault" when the game suffers from it, "good" when not.
    [TestHook("KyPerformanceAndNetworking.faultMade")]
    private static string FaultMade(string name)
    {
        string result = Faults[name]() ? Fault : Good;
        ModLog.Info($"FaultTestHooks.FaultMade: {name}, returns {result}");
        return result;
    }

    private static bool BrokenHealth()
    {
        GameObject animal = Make("Boar", 1f);
        Character body = animal.GetComponent<Character>();
        body.SetHealth(float.NaN);
        bool broken = float.IsNaN(body.GetHealth());
        ZNetScene.instance.Destroy(animal);
        return broken;
    }

    private static bool MissingEffect()
    {
        var list = new EffectList
        {
            m_effectPrefabs = new[] { new EffectList.EffectData { m_enabled = true, m_variant = -1 } }
        };
        Vector3 at = Player.m_localPlayer.transform.position;
        return Throws(() => list.Create(at, Quaternion.identity));
    }

    private static bool BreedsUntamed()
    {
        GameObject animal = Make("Boar", 1f);
        Procreation breeding = animal.GetComponent<Procreation>();
        Tame(breeding) = null;
        MethodInfo procreate = AccessTools.Method(typeof(Procreation), "Procreate");
        bool throws = Throws(() => procreate.Invoke(breeding, null));
        ZNetScene.instance.Destroy(animal);
        return throws;
    }

    // needs a burning fire; the extra entries are taken out again
    private static bool LitFiveTimes()
    {
        List<ZSFX> loops = Loops(AudioMan.instance);
        ZSFX sound = loops.First(one => one != null);
        MethodInfo register = AccessTools.Method(typeof(AudioMan), "RegisterLoopingSound");
        for (int i = 1; i < Times; i++)
        {
            register.Invoke(AudioMan.instance, new object[] { sound });
        }

        int entries = loops.Count(one => one == sound);
        while (loops.Count(one => one == sound) > 1)
        {
            loops.Remove(sound);
        }

        ModLog.Info($"FaultTestHooks.LitFiveTimes: {sound.name} is in the list {entries} time(s)");
        return entries > 1;
    }

    // a floor four metres below the ground with a stone on it; the game's own check looks at the stone
    private static bool ItemBelow()
    {
        Vector3 place = Player.m_localPlayer.transform.position + new Vector3(0f, 0f, 12f);
        float height = ZoneSystem.instance.GetGroundHeight(place) - Below;
        SceneTestHooks.Put("wood_floor", place, height, 1, 0);
        ItemDrop stone = Make("Stone", 0f).GetComponent<ItemDrop>();
        stone.transform.position = new Vector3(place.x, height + AboveFloor, place.z);
        Physics.SyncTransforms();
        AccessTools.Method(typeof(ItemDrop), "TerrainCheck").Invoke(stone, null);
        bool lifted = stone.transform.position.y > height + 1f;
        ZNetScene.instance.Destroy(stone.gameObject);
        return lifted;
    }

    // somebody else has just put four more stacks into the chest: his PC wrote the record, and now it is opened here
    private static bool OldContent()
    {
        Container chest = Chest(5f, 1);
        Container other = Chest(8f, FullStacks);
        // the game keeps them as bytes
        byte[] items = other.GetComponent<ZNetView>().GetZDO().GetByteArray(ZDOVars.s_items);
        chest.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_items, items);
        chest.SetInUse(true);
        int stacks = chest.GetInventory().NrOfItems();
        chest.SetInUse(false);
        ModLog.Info($"FaultTestHooks.OldContent: {stacks} stack(s) are shown, {FullStacks} are in it");
        return stacks != FullStacks;
    }

    private static Container Chest(float side, int stacks)
    {
        Vector3 place = Player.m_localPlayer.transform.position + new Vector3(side, 0f, 4f);
        float height = ZoneSystem.instance.GetGroundHeight(place);
        Container chest = SceneTestHooks.Put("piece_chest_wood", place, height, 1, 0).GetComponent<Container>();
        GameObject wood = ZNetScene.instance.GetPrefab("Wood");
        for (int i = 0; i < stacks; i++)
        {
            ItemDrop.ItemData item = wood.GetComponent<ItemDrop>().m_itemData.Clone();
            item.m_dropPrefab = wood;
            item.m_stack = item.m_shared.m_maxStackSize;
            chest.GetInventory().AddItem(item);
        }

        return chest;
    }

    private static GameObject Make(string prefab, float up)
    {
        Vector3 at = Player.m_localPlayer.transform.position + new Vector3(0f, up, 15f);
        return Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), at, Quaternion.identity);
    }

    private static bool Throws(Action act)
    {
        bool throws = false;
        try
        {
            act();
        }
        catch (Exception ex)
        {
            throws = true;
            ModLog.Info($"FaultTestHooks.Throws: {ex.GetType().FullName}: {ex.InnerException?.Message ?? ex.Message}");
        }

        return throws;
    }
}
