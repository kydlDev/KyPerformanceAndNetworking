// FarChanges.cs - Changes of buildings far from a player go to him together (NET-25). Off by default.

// kydl:read-only-observer - it only asks which parts a prefab has; no creature is touched.

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Changes of buildings, chests, doors and fires far from a player go to him together (NET-25). Never held back:
///     creatures, players, items, ships and carts.
/// </summary>
internal static class FarChanges
{
    private static readonly Dictionary<int, bool> Kinds = new();
    private static readonly FarPause Pause = new();

    /// <summary>The server has just collected what this player gets: what may wait goes out of the list.</summary>
    internal static void Hold(ZDOMan.ZDOPeer peer, List<ZDO> list)
    {
        int before = list.Count;
        if (ZNet.instance.IsServer() && before > 0 &&
            !Pause.IsOpen(peer.m_peer.m_uid, Time.realtimeSinceStartupAsDouble))
        {
            Vector3 place = peer.m_peer.GetRefPos();
            list.RemoveAll(record => FarPause.Waits(Vector3.Distance(place, record.GetPosition()), IsStill(record),
                Knows(peer, record), peer.m_forceSend.Contains(record.m_uid)));
        }

        FarChangesFeature.Changes.Counter.Count(list.Count < before);
        if (RuleLog.Due("FarChanges.Hold", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarChanges.Hold", RuleLog.DetailSeconds, $"FarChanges.Hold: {before - list.Count} of " +
                                                                    $"{before} wait");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FarChanges.Forget: {Kinds.Count} kind(s)");
        Kinds.Clear();
        Pause.Clear();
    }

    private static bool Knows(ZDOMan.ZDOPeer peer, ZDO record)
    {
        bool knows = peer.m_zdos.TryGetValue(record.m_uid, out ZDOMan.ZDOPeer.PeerZDOInfo info) &&
                     info.m_ownerRevision >= record.OwnerRevision;
        return RuleLog.Decision("FarChanges.Knows", knows);
    }

    // a mod can register its prefabs late, so only a prefab that was found is remembered
    private static bool Moves(GameObject model)
    {
        bool drives = model.GetComponent<Ship>() != null || model.GetComponent<Vagon>() != null;
        return RuleLog.Decision("FarChanges.Moves",
            drives || model.GetComponent<Character>() != null || model.GetComponent<ItemDrop>() != null);
    }

    private static bool IsStill(ZDO record)
    {
        int prefab = record.GetPrefab();
        if (!Kinds.TryGetValue(prefab, out bool still))
        {
            GameObject model = ZNetScene.instance.GetPrefab(prefab);
            still = model != null && model.GetComponent<Piece>() != null && !Moves(model);
            if (model != null)
            {
                Kinds[prefab] = still;
            }
        }

        return RuleLog.Decision("FarChanges.IsStill", still);
    }
}
