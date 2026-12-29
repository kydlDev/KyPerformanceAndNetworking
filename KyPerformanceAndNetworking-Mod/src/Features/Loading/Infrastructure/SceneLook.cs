// SceneLook.cs - Leaves out the look at all objects around the player while nothing changed (STR-01).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Leaves out the look at all objects around the player while nothing changed (STR-01). In a large town that look
///     goes over tens of thousands of records, thirty times a second.
/// </summary>
internal static class SceneLook
{
    private static readonly AccessTools.FieldRef<ZNetScene, List<ZDO>> Near =
        AccessTools.FieldRefAccess<ZNetScene, List<ZDO>>("m_tempCurrentObjects");

    private static readonly AccessTools.FieldRef<ZNetScene, List<ZDO>> Far =
        AccessTools.FieldRefAccess<ZNetScene, List<ZDO>>("m_tempCurrentDistantObjects");

    private static readonly SceneCalm Calm = new();

    /// <summary>A server that runs creatures looks in its own way; it returns whether it did (OWN-13).</summary>
    internal static Func<bool> Instead { get; set; }

    /// <summary>Expected outcome: true when the game must look now.</summary>
    internal static bool Begin()
    {
        bool other = Instead?.Invoke() == true;
        bool book = !other && SceneBook.MayRun();
        if (book)
        {
            Calm.Clear();
            SceneBook.Run(ZNetScene.instance);
        }
        else
        {
            SceneBook.Close();
        }

        Vector2s zone = ZoneSystem.GetZone(ZNet.instance.GetReferencePosition());
        int distance = ZNet.instance.GetSyncedSimulationDistance().TotalSimulationDistance;
        bool look = !other && !book && Calm.MustLook((zone.x, zone.y, distance), SpareTime.Loading,
            Time.unscaledTimeAsDouble);
        ArrivalUnits.Look.Counter.Count(look);
        if (RuleLog.Due("SceneLook.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneLook.Begin", RuleLog.DetailSeconds, $"SceneLook.Begin: zone {zone.x}/{zone.y}, " +
                                                                    $"returns {look}");
        }

        return look;
    }

    internal static void End(ZNetScene scene)
    {
        bool safety = Calm.WasSafetyLook;
        int waiting = Waiting(scene, Near(scene)) + Waiting(scene, Far(scene));
        Calm.Looked(waiting == 0 && ObjectRemoval.Left == 0);
        if (safety && CheckMode.On)
        {
            // what another mod keeps alive far away is found by this look, and nobody has to tell about it
            int missing = waiting == 0 ? 0 : MissingHere(scene);
            ArrivalUnits.Look.Compare(missing == 0, $"{missing} object(s) are missing that nobody told about");
        }

        if (RuleLog.Due("SceneLook.End", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneLook.End", RuleLog.DetailSeconds, $"SceneLook.End: safety={safety}, {waiting} to " +
                                                                  $"come, {ObjectRemoval.Left} to go");
        }
    }

    /// <summary>A record is in another zone since now, or it is new.</summary>
    internal static void Moved(ZDO record)
    {
        bool matters = !SceneBook.IsOpen && (record.Created || IsNear(record.GetPosition()));
        if (SceneBook.IsOpen)
        {
            SceneBook.Tell(record);
        }

        if (matters)
        {
            Calm.News();
        }

        if (RuleLog.Due("SceneLook.Moved", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneLook.Moved", RuleLog.DetailSeconds, $"SceneLook.Moved: matters={matters}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SceneLook.Forget: world={ZNet.instance != null}");
        SceneBook.Close();
        Calm.Clear();
    }

    // on a server most news comes from places far away from it; a zone more than needed does no harm
    private static bool IsNear(Vector3 place)
    {
        Vector2s here = ZoneSystem.GetZone(ZNet.instance.GetReferencePosition());
        Vector2s there = ZoneSystem.GetZone(place);
        int reach = ZNet.instance.GetSyncedSimulationDistance().TotalSimulationDistance + 1;
        bool near = Mathf.Abs(here.x - there.x) <= reach && Mathf.Abs(here.y - there.y) <= reach;
        if (RuleLog.Due("SceneLook.IsNear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneLook.IsNear", RuleLog.DetailSeconds, $"SceneLook.IsNear: {place}, returns {near}");
        }

        return near;
    }

    private static int MissingHere(ZNetScene scene)
    {
        int missing = Near(scene).Concat(Far(scene)).Count(record =>
            !record.Created && scene.IsPrefabZDOValid(record) && IsNear(record.GetPosition()));
        ModLog.Verbose($"SceneLook.MissingHere: returns {missing}");
        return missing;
    }

    // one whose prefab is unknown will never come, so nobody waits for it
    private static int Waiting(ZNetScene scene, List<ZDO> records)
    {
        int waiting = 0;
        foreach (ZDO record in records)
        {
            waiting += record.Created || !scene.IsPrefabZDOValid(record) ? 0 : 1;
        }

        if (RuleLog.Due("SceneLook.Waiting", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneLook.Waiting", RuleLog.DetailSeconds, $"SceneLook.Waiting: {waiting} of " +
                                                                      $"{records.Count}");
        }

        return waiting;
    }
}
