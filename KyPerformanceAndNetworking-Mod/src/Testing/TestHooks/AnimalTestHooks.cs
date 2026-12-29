// AnimalTestHooks.cs - DrakesTestLab hooks: has an animal fallen through its floor or left its pen?

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks: has an animal fallen through its floor or left its pen (REN-36)?</summary>
internal static class AnimalTestHooks
{
    // a step down from a stair is less
    private const float Fallen = 1.5f;
    private const float Far = 12f;
    private const int Shown = 20;

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Objects =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

    private static readonly Dictionary<ZDOID, Vector3> Places = new();

    /// Remembers where every animal of the world that this PC knows stands. Returns how many.
    [TestHook("KyPerformanceAndNetworking.animalsBegin")]
    private static int Begin()
    {
        Places.Clear();
        foreach (ZDO one in All())
        {
            Places[one.m_uid] = one.GetPosition();
        }

        ModLog.Info($"AnimalTestHooks.Begin: {Places.Count} animal(s)");
        return Places.Count;
    }

    /// Returns "fallen N, gone N, far N of N": lower than before, not there any more, more than 12 m away.
    [TestHook("KyPerformanceAndNetworking.animalsNow")]
    private static string Now()
    {
        int fallen = 0, far = 0, standing = 0;
        int gone = Places.Keys.Count(id => ZDOMan.instance.GetZDO(id) == null);
        foreach (KeyValuePair<ZDOID, Vector3> one in Places)
        {
            ZDO record = ZDOMan.instance.GetZDO(one.Key);
            Vector3 at = record?.GetPosition() ?? one.Value;
            bool falls = record != null && one.Value.y - at.y > Fallen;
            fallen += falls ? 1 : 0;

            far += Utils.DistanceXZ(at, one.Value) > Far ? 1 : 0;
            standing += record is { Created: true } ? 1 : 0;
            if (falls && fallen <= Shown)
            {
                ModLog.Info($"AnimalTestHooks: fallen from {one.Value} to {at}, {NameOf(record)}");
            }
        }

        string text = $"fallen {fallen}, gone {gone}, far {far} of {Places.Count}, objects {standing}";
        ModLog.Info($"AnimalTestHooks.Now: {text}");
        return text;
    }

    private static string NameOf(ZDO record)
    {
        GameObject prefab = ZNetScene.instance.GetPrefab(record.GetPrefab());
        return prefab == null ? "unknown" : prefab.name;
    }

    private static IEnumerable<ZDO> All()
    {
        ModLog.Verbose($"AnimalTestHooks.All: of {ZDOMan.instance.NrOfObjects()} record(s)");
        return Objects(ZDOMan.instance).Values.Where(record =>
            ZNetScene.instance.GetPrefab(record.GetPrefab()) is { } kind && kind.GetComponent<Character>() != null &&
            kind.GetComponent<Player>() == null);
    }
}
