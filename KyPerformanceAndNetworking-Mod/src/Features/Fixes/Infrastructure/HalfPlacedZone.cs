// HalfPlacedZone.cs - A new zone failed half way: take away what was placed, so the next try does not place it twice
// (FIX-10).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Domain;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     A new zone failed half way: take away what was placed, so the next try does not place it twice (FIX-10). The
///     game marks a zone as finished only at the very end. After an error it starts again with everything, in every
///     tenth of a second. The third failure keeps what is there and counts as finished, so nobody waits for ever.
/// </summary>
internal static class HalfPlacedZone
{
    private const int MostTries = 3;

    private static readonly AccessTools.FieldRef<ZDOMan, uint> NextNumber =
        AccessTools.FieldRefAccess<ZDOMan, uint>("m_nextUid");

    private static readonly AccessTools.FieldRef<ZoneSystem, HashSet<Vector2s>> Finished =
        AccessTools.FieldRefAccess<ZoneSystem, HashSet<Vector2s>>("m_generatedZones");

    private static readonly AccessTools.FieldRef<ZoneSystem, List<GameObject>> Ghosts =
        AccessTools.FieldRefAccess<ZoneSystem, List<GameObject>>("m_tempSpawnedObjects");

    private static readonly Retries<Vector2s> Tries = new(MostTries);

    /// <summary>
    ///     What is needed to undo: the first new record number, the game's luck, and whether the place in the zone was
    ///     there already. Empty when nothing new is placed.
    /// </summary>
    internal static (uint First, Random.State Luck, bool HadPlace)? Remember(
        ZoneSystem zones, Vector2s zone, ZoneSystem.SpawnMode mode)
    {
        bool places = mode != ZoneSystem.SpawnMode.Client && !Finished(zones).Contains(zone);
        if (RuleLog.Due("HalfPlacedZone.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HalfPlacedZone.Remember", RuleLog.DetailSeconds,
                $"HalfPlacedZone.Remember: {zone.x}/{zone.y}, places={places}");
        }

        // null: the zone was made before, an error in it cannot double anything
        return places ? (NextNumber(ZDOMan.instance), Random.state, HasPlace(zones, zone)) : null;
    }

    /// <summary>
    ///     Expected outcome: true when the zone stays as it is and counts as finished; otherwise nothing of it is left.
    /// </summary>
    internal static bool Settle(ZoneSystem zones, Vector2s zone, ZoneSystem.SpawnMode mode, ref GameObject root,
        (uint First, Random.State Luck, bool HadPlace) start, Exception fault)
    {
        ZNetView.FinishGhostInit();
        WearNTear.m_randomInitialDamage = false;
        Random.state = start.Luck;
        bool again = Tries.Again(zone);
        ModLog.Warn($"Zone {zone.x}/{zone.y} could not be finished " +
                    $"({(again ? "next try follows" : "stays as it is")}): {fault}");
        if (again)
        {
            int gone = TakeAway(start.First);
            SetPlace(zones, zone, start.HadPlace);
            ModLog.Verbose($"HalfPlacedZone.Settle: {gone} object(s) taken away");
        }
        else
        {
            Finished(zones).Add(zone);
        }

        // the game's own end of a zone that is only made for somebody else
        Ghosts(zones).ForEach(Object.Destroy);
        Ghosts(zones).Clear();
        if ((again || mode == ZoneSystem.SpawnMode.Ghost) && root != null)
        {
            Object.Destroy(root);
            root = null;
        }

        ModLog.Verbose($"HalfPlacedZone.Settle: {zone.x}/{zone.y}, returns {!again}");
        return !again;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"HalfPlacedZone.Forget: at most {MostTries} tries again");
        Tries.Clear();
    }

    // new records get rising numbers, so everything since the start is ours
    private static int TakeAway(uint first)
    {
        ZDOMan man = ZDOMan.instance;
        int gone = 0;
        for (uint number = first; number < NextNumber(man); number++)
        {
            ZDO record = man.GetZDO(new ZDOID(ZDOMan.GetSessionID(), number));
            if (record != null)
            {
                Destroy(man, record);
                gone++;
            }
        }

        ModLog.Verbose($"HalfPlacedZone.TakeAway: from {first}, returns {gone}");
        return gone;
    }

    private static void Destroy(ZDOMan man, ZDO record)
    {
        ZNetView view = ZNetScene.instance.FindInstance(record);
        ModLog.Verbose($"HalfPlacedZone.Destroy: {record.m_uid}, has an object={view != null}");
        if (view != null)
        {
            ZNetScene.instance.Destroy(view.gameObject);
        }
        else
        {
            man.DestroyZDO(record);
        }
    }

    private static bool HasPlace(ZoneSystem zones, Vector2s zone)
    {
        bool result = zones.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance place) &&
                      place.m_placed;
        return RuleLog.Decision("HalfPlacedZone.HasPlace", result);
    }

    private static void SetPlace(ZoneSystem zones, Vector2s zone, bool placed)
    {
        bool known = zones.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance place);
        ModLog.Verbose($"HalfPlacedZone.SetPlace: known={known}, placed={placed}");
        if (known)
        {
            place.m_placed = placed;
            zones.m_locationInstances[zone] = place;
        }
    }
}
