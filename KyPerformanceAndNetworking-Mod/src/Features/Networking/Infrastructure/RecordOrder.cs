// RecordOrder.cs - Puts the records that wait for a player into the order to send (NET-05).

// kydl:read-only-observer - it only asks which parts a prefab has; no creature is touched.

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Puts the records that wait for a player into the order to send (NET-05). The game sorts all of them for every
///     player and turn, by fixed priorities, and leaves out what is far away while ten near ones wait.
/// </summary>
internal static class RecordOrder
{
    // the game's own numbers: what waited longer comes earlier
    private const float LongestWait = 100f;
    private const float MetresPerSecond = 1.5f;

    // with fewer near ones the game adds the far ones itself
    private const int GameAddsFar = 10;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>> Far =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>>("m_tempToSyncDistant");

    private static readonly SendOrder<ZDO> Order = new();
    private static readonly Dictionary<int, SendClass> Kinds = new();

    /// <param name="man">The game's records.</param>
    /// <param name="waiting">What waits; it is in order afterwards.</param>
    /// <param name="place">Near what is first.</param>
    /// <param name="peer">Who gets it.</param>
    /// <param name="loading">Is he still loading, so that ground and walls count most?</param>
    internal static void Sort(ZDOMan man, List<ZDO> waiting, Vector3 place, ZDOMan.ZDOPeer peer, bool loading)
    {
        float now = Time.time;
        bool addFar = waiting.Count >= GameAddsFar;
        foreach (ZDO record in waiting)
        {
            (SendClass kind, float value) = Rank(record, place, peer, now);
            Order.Add(record, kind, value);
        }

        int far = 0;
        foreach (ZDO record in Far(man))
        {
            if (addFar && peer.ShouldSend(record))
            {
                Order.Add(record, SendClass.Scenery, Value(record, place, peer, now));
                far++;
            }
        }

        Order.MoveTo(waiting, loading);
        NetworkingFeature.Order.Counter.Count(waiting.Count > 0);
        if (RuleLog.Due("RecordOrder.Sort", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordOrder.Sort", RuleLog.DetailSeconds,
                $"RecordOrder.Sort: {waiting.Count} waiting for {peer.m_peer.m_playerName}, {far} of them far away");
        }
    }

    /// <summary>In which class a record waits for this player, and how early it goes there.</summary>
    internal static (SendClass Kind, float Value) Rank(ZDO record, Vector3 place, ZDOMan.ZDOPeer peer, float now)
    {
        SendClass kind = KindOf(record);
        SendClass result = IsUrgent(record, kind, peer) ? SendClass.Urgent : InTime(record, kind, peer, now);
        return RuleLog.Decision("RecordOrder.Rank", (result, Value(record, place, peer, now)));
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RecordOrder.Forget: {Kinds.Count} prefab(s)");
        Kinds.Clear();
    }

    // a new owner, or a player or creature this player does not know yet; new walls and trees can wait
    private static bool IsUrgent(ZDO record, SendClass kind, ZDOMan.ZDOPeer peer)
    {
        bool result = peer.m_zdos.TryGetValue(record.m_uid, out ZDOMan.ZDOPeer.PeerZDOInfo info)
            ? record.OwnerRevision > info.m_ownerRevision
            : kind is SendClass.Fight or SendClass.Actor;
        return RuleLog.Decision("RecordOrder.IsUrgent", result);
    }

    // what this player does not know yet waits in one line, the nearest first, or a new town would push everything
    // aside; before, far chests and trees took turns with the floor he was about to stand on
    private static SendClass InTime(ZDO record, SendClass kind, ZDOMan.ZDOPeer peer, float now)
    {
        SendClass result = peer.m_zdos.TryGetValue(record.m_uid, out ZDOMan.ZDOPeer.PeerZDOInfo info)
            ? SendLimits.Of(kind, true, now - info.m_syncTime)
            : NewOne(kind);
        return RuleLog.Decision("RecordOrder.InTime", result);
    }

    private static SendClass NewOne(SendClass kind)
    {
        return RuleLog.Decision("RecordOrder.NewOne", kind is SendClass.Interactive or SendClass.Scenery
            ? SendClass.World
            : kind);
    }

    private static float Value(ZDO record, Vector3 place, ZDOMan.ZDOPeer peer, float now)
    {
        bool known = peer.m_zdos.TryGetValue(record.m_uid, out ZDOMan.ZDOPeer.PeerZDOInfo info);
        float waited = known
            ? Mathf.Clamp(now - info.m_syncTime, 0f, LongestWait)
            : LongestWait;
        float value = Vector3.Distance(record.GetPosition(), place) - waited * MetresPerSecond -
                      SendRules.Lead(record.Type == ZDO.ObjectType.Terrain, known);
        if (RuleLog.Due("RecordOrder.Value", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordOrder.Value", RuleLog.DetailSeconds, $"RecordOrder.Value: waited={waited:0.0}s -> " +
                                                                      $"{value:0.0}");
        }

        return value;
    }

    private static SendClass KindOf(ZDO record)
    {
        int prefab = record.GetPrefab();
        if (!Kinds.TryGetValue(prefab, out SendClass kind))
        {
            GameObject model = ZNetScene.instance.GetPrefab(prefab);
            kind = model == null ? SendClass.Scenery : KindOf(model);
            if (model != null)
            {
                Kinds[prefab] = kind;
            }
        }

        SendClass now = kind == SendClass.Actor && record.GetBool(ZDOVars.s_haveTargetHash) ? SendClass.Fight : kind;
        if (RuleLog.Due("RecordOrder.KindOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordOrder.KindOf", RuleLog.DetailSeconds, $"RecordOrder.KindOf: prefab={prefab} -> {now}");
        }

        return now;
    }

    // a mod can register its prefabs late, so only a prefab that was found is remembered
    private static SendClass KindOf(GameObject model)
    {
        SendClass kind = SendClass.Scenery;
        if (HasAny(model, typeof(Character), typeof(Projectile), typeof(Ship), typeof(Vagon), typeof(Fish)))
        {
            kind = SendClass.Actor;
        }
        else if (HasAny(model, typeof(Door), typeof(Container), typeof(CraftingStation), typeof(Smelter),
                     typeof(ItemDrop), typeof(Fireplace), typeof(CookingStation), typeof(Fermenter), typeof(Sign)))
        {
            kind = SendClass.Interactive;
        }
        else if (HasAny(model, typeof(WearNTear), typeof(Piece), typeof(TerrainComp)))
        {
            kind = SendClass.World;
        }
        else
        {
            // trees, rocks and all the rest
        }

        ModLog.Verbose($"RecordOrder.KindOf: {model.name} is {kind}");
        return kind;
    }

    private static bool HasAny(GameObject model, params Type[] parts)
    {
        return RuleLog.Decision("RecordOrder.HasAny", Array.Exists(parts, part => model.GetComponent(part) != null));
    }
}
