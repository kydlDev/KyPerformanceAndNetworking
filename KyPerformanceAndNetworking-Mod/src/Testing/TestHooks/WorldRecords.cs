// WorldRecords.cs - what stands in the world of a test, and a clean and settled ground before the next one begins.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     What stands in the world of a test, and a clean and settled ground before the next one begins (user,
///     2026-12-30). A test that stops early takes nothing away, so its things would stand in the way of all later ones.
///     On KyFlat nothing grows by itself, so everything goes that was not there before the first test, at any distance.
/// </summary>
internal static class WorldRecords
{
    // the number in every copy of KyFlat, whatever the lab calls it
    private const long KyFlat = 5427466104L;

    // KyFlat grows nothing inside this circle around the middle of the world
    private const float FlatMetres = 600f;
    private const float QuietSeconds = 1f;
    private const float LongestSeconds = 30f;

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Records =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

    private static HashSet<(int Kind, Vector3Int Place)> _first;
    private static int _count;
    private static float _since;
    private static float _began;

    /// <summary>Takes one thing out of the world, whether it is loaded here or not.</summary>
    internal static void Remove(ZDO record)
    {
        record.SetOwner(ZDOMan.GetSessionID());
        ZNetView view = ZNetScene.instance.FindInstance(record);
        if (view != null)
        {
            ZNetScene.instance.Destroy(view.gameObject);
        }
        else
        {
            ZDOMan.instance.DestroyZDO(record);
        }
    }

    /// <summary>Expected outcome: how many things of earlier tests were taken away.</summary>
    internal static int Clean()
    {
        var all = Records(ZDOMan.instance).Values.Where(one => one.Persistent && IsThing(one)).ToList();
        // by kind and place: after a new login the same things have other numbers
        _first ??= new HashSet<(int, Vector3Int)>(all.Select(Key));
        bool flat = ZNet.World != null && ZNet.World.m_uid == KyFlat;
        var gone = all
            .Where(one => SceneTestHooks.IsMarked(one) || (flat && !_first.Contains(Key(one)) && !GrewThere(one)))
            .ToList();
        string kinds = string.Join(", ", gone.GroupBy(one => one.GetPrefab()).OrderByDescending(kind => kind.Count())
            .Take(5).Select(kind => $"{kind.Count()} {ZNetScene.instance.GetPrefab(kind.Key).name}"));
        gone.ForEach(Remove);
        (_count, _since, _began) = (-1, Time.time, Time.time);
        ModLog.Info($"WorldRecords.Clean: {gone.Count} thing(s) of earlier tests: {kinds}; KyFlat={flat}");
        return gone.Count;
    }

    /// Is the ground settled after the test before: the number of objects stays, no item lies about, no smoke is left?
    /// Returns "settled", or what is still there.
    [TestHook("KyPerformanceAndNetworking.arenaSettled")]
    private static string ArenaSettled()
    {
        int count = ZNetScene.instance.NrOfInstances();
        int items = Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None).Length;
        int smoke = Object.FindObjectsByType<Smoke>(FindObjectsSortMode.None).Length;
        if (count != _count || items + smoke > 0)
        {
            (_count, _since) = (count, Time.time);
        }

        string text = $"{count} objects, {items} items, {smoke} puffs of smoke";
        bool late = Time.time - _began > LongestSeconds;
        if (late)
        {
            ModLog.Warn($"WorldRecords.ArenaSettled: not settled after {LongestSeconds:0} s, the test begins: {text}");
        }

        return late || Time.time - _since >= QuietSeconds ? "settled" : text;
    }

    private static (int Kind, Vector3Int Place) Key(ZDO record)
    {
        return (record.GetPrefab(), Vector3Int.RoundToInt(record.GetPosition()));
    }

    // what the game let grow outside the flat circle stays: a zone that was filled once is never filled again
    private static bool GrewThere(ZDO record)
    {
        Vector3 place = record.GetPosition();
        GameObject model = ZNetScene.instance.GetPrefab(record.GetPrefab());
        bool grew = new Vector2(place.x, place.z).magnitude > FlatMetres &&
                    ZoneSystem.instance.m_vegetation.Exists(one => one.m_prefab == model);
        return RuleLog.Decision("WorldRecords.GrewThere", grew);
    }

    // players, and what the game keeps for each zone, stay
    private static bool IsThing(ZDO record)
    {
        GameObject model = ZNetScene.instance.GetPrefab(record.GetPrefab());
        return model != null && !model.name.StartsWith("_") && model.GetComponent<Player>() == null;
    }
}
