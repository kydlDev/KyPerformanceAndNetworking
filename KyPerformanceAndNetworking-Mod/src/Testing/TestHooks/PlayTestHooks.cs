// PlayTestHooks.cs - the DrakesTestLab hooks for the changes of the gameplay: raids, tames, harvest, shields, marks.

// kydl:read-only-observer - the animal it tames is its own and is taken away in the same moment.

using System;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks for the changes of the gameplay: raids, tames, harvest, shields, marks.</summary>
internal static class PlayTestHooks
{
    private const float RaidMetres = 600f;

    private static readonly AccessTools.FieldRef<SE_Shield, float> Lost =
        AccessTools.FieldRefAccess<SE_Shield, float>("m_damage");

    /// A raid begins 600 m away, where nobody is. Returns whether it runs.
    [TestHook("KyPerformanceAndNetworking.raidFarAway")]
    private static bool RaidFarAway(string name)
    {
        Vector3 at = Player.m_localPlayer.transform.position + new Vector3(RaidMetres, 0f, 0f);
        RandEventSystem.instance.SetRandomEventByName(name, at);
        return RandEventSystem.instance.GetCurrentRandomEvent() != null;
    }

    /// How many seconds of the raid are over; -1 when there is none.
    [TestHook("KyPerformanceAndNetworking.raidSeconds")]
    private static int RaidSeconds()
    {
        RandomEvent raid = RandEventSystem.instance.GetCurrentRandomEvent();
        return raid == null ? -1 : (int)raid.m_time;
    }

    /// The raid is over. Returns whether there is still one.
    [TestHook("KyPerformanceAndNetworking.raidEnd")]
    private static bool RaidEnd()
    {
        RandEventSystem.instance.ResetRandomEvent();
        return RandEventSystem.instance.GetCurrentRandomEvent() != null;
    }

    /// An animal that guards its place is tamed, then taken away. Returns "guards" or "free".
    [TestHook("KyPerformanceAndNetworking.tameOne")]
    private static string TameOne(string prefab)
    {
        Vector3 at = Player.m_localPlayer.transform.position + new Vector3(0f, 1f, 15f);
        GameObject made = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), at, Quaternion.identity);
        MonsterAI animal = made.GetComponent<MonsterAI>();
        animal.SetPatrolPoint();
        animal.MakeTame();
        bool guards = made.GetComponent<ZNetView>().GetZDO().GetBool(ZDOVars.s_patrol);
        ZNetScene.instance.Destroy(made);
        return guards ? "guards" : "free";
    }

    /// The player picks every plant of one kind, as with the use key. Returns how many.
    [TestHook("KyPerformanceAndNetworking.pickAll")]
    private static int PickAll(string prefab)
    {
        var plants = Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None)
            .Where(one => one.name.StartsWith(prefab)).ToList();
        plants.ForEach(one => one.Interact(Player.m_localPlayer, false, false));
        return plants.Count;
    }

    /// Takes every piece of an item out of the player's bag. Returns how many are left.
    [TestHook("KyPerformanceAndNetworking.bagWithout")]
    private static int BagWithout(string prefab)
    {
        string name = ZNetScene.instance.GetPrefab(prefab).GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
        Inventory bag = Player.m_localPlayer.GetInventory();
        bag.RemoveItem(name, bag.CountItems(name));
        return bag.CountItems(name);
    }

    /// What a new magic shield loses by one hit that carries strength against creatures and against wood.
    [TestHook("KyPerformanceAndNetworking.shieldLoss")]
    private static int ShieldLoss(float slash, float wood)
    {
        SEMan effects = Player.m_localPlayer.GetSEMan();
        int kind = ObjectDB.instance.m_StatusEffects.OfType<SE_Shield>().First().NameHash();
        effects.AddStatusEffect(kind, true);
        if (effects.GetStatusEffect(kind) is not SE_Shield shield)
        {
            throw new InvalidOperationException("the player got no magic shield");
        }

        float before = Lost(shield);
        var hit = new HitData { m_point = Player.m_localPlayer.transform.position };
        hit.m_damage.m_slash = slash;
        hit.m_damage.m_chop = wood;
        shield.OnDamaged(hit, null);
        int lost = Mathf.RoundToInt(Lost(shield) - before);
        effects.RemoveStatusEffect(kind, true);
        ModLog.Info($"PlayTestHooks.ShieldLoss: {slash:0} and {wood:0} against wood, returns {lost}");
        return lost;
    }

    /// Marks the pieces of the scene wrongly as visible from afar. Returns how many are marked.
    [TestHook("KyPerformanceAndNetworking.markFar")]
    private static int MarkFar()
    {
        SceneTestHooks.Marked().ForEach(piece => piece.GetComponent<ZNetView>().GetZDO().SetDistant(true));
        return MarkedFar();
    }

    /// How many pieces of the scene are marked as visible from afar.
    [TestHook("KyPerformanceAndNetworking.markedFar")]
    private static int MarkedFar()
    {
        return SceneTestHooks.Marked().Count(piece => piece.GetComponent<ZNetView>().GetZDO().Distant);
    }
}
