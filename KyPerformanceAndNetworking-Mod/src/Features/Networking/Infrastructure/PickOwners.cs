// PickOwners.cs - Bushes and mushrooms belong to the player who stands in front of them (OWN-08).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Bushes and mushrooms belong to the player who stands in front of them (OWN-08). Runs right after the game went
///     through everything around him and uses its list.
/// </summary>
internal static class PickOwners
{
    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>> Near =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>>("m_tempNearObjects");

    private static readonly Dictionary<int, bool> Kinds = new();

    internal static void Take(ZDOMan man, Vector3 place, long player)
    {
        int taken = 0;
        if (LifecycleRules.IsAttached(NetworkingFeature.Belongings.State))
        {
            foreach (ZDO record in Near(man))
            {
                taken += record.HasOwner() && record.GetOwner() != player && IsPickable(record.GetPrefab()) &&
                         TakesOver(record, place, player)
                    ? 1
                    : 0;
            }
        }

        NetworkingFeature.Belongings.Counter.Count(taken > 0);
        if (RuleLog.Due("PickOwners.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PickOwners.Take", RuleLog.DetailSeconds, $"PickOwners.Take: {taken} for {player}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PickOwners.Forget: {Kinds.Count} prefab(s)");
        Kinds.Clear();
    }

    private static bool TakesOver(ZDO record, Vector3 place, long player)
    {
        Vector3 at = record.GetPosition();
        float ownersDistance = Vector3.Distance(at, PlaceOf(record.GetOwner()));
        bool takes = PickRules.ChangesHands(Vector3.Distance(at, place), ownersDistance);
        if (takes)
        {
            record.SetOwner(player);
        }

        if (RuleLog.Due("PickOwners.TakesOver", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PickOwners.TakesOver", RuleLog.DetailSeconds, $"PickOwners.TakesOver: returns {takes}");
        }

        return takes;
    }

    // an owner who is gone counts as far away; the game gives it to somebody in the same round
    private static Vector3 PlaceOf(long owner)
    {
        ZNetPeer peer = ZNet.instance.GetPeer(owner);
        Vector3 elsewhere = owner == ZDOMan.GetSessionID()
            ? ZNet.instance.GetReferencePosition()
            : Vector3.positiveInfinity;
        if (RuleLog.Due("PickOwners.PlaceOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PickOwners.PlaceOf", RuleLog.DetailSeconds, $"PickOwners.PlaceOf: {owner}, " +
                                                                       $"peer={peer != null}");
        }

        return peer?.m_refPos ?? elsewhere;
    }

    private static bool IsPickable(int prefab)
    {
        if (!Kinds.TryGetValue(prefab, out bool pickable))
        {
            GameObject model = ZNetScene.instance.GetPrefab(prefab);
            pickable = model != null && model.GetComponent<Pickable>() != null;
            Kinds[prefab] = pickable;
        }

        if (RuleLog.Due("PickOwners.IsPickable", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PickOwners.IsPickable", RuleLog.DetailSeconds, $"PickOwners.IsPickable: {prefab} -> " +
                                                                          $"{pickable}");
        }

        return pickable;
    }
}
