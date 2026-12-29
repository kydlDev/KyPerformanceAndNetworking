// NewPlaces.cs - What this PC runs and what moved since it was told last (NET-12).

// kydl:read-only-observer - it only asks where the figures are.

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>What this PC runs and what moved since it was told last (NET-12).</summary>
internal static class NewPlaces
{
    private const int MostTold = 1000;
    private const float Moved = 0.02f;
    private static readonly Dictionary<ZDOID, Vector3> Told = new();

    /// <summary>What this PC runs and what moved: players first, then the rest.</summary>
    internal static List<ZDO> Find()
    {
        var movers = new List<ZDO>();
        foreach (Character one in Character.GetAllCharacters())
        {
            ZDO record = RecordOf(one);
            if (RunsHere(record) && (!Told.TryGetValue(record.m_uid, out Vector3 last) ||
                                     Vector3.Distance(last, record.GetPosition()) > Moved) &&
                EasyGuesses.IsNews(record))
            {
                Told[record.m_uid] = record.GetPosition();
                movers.Insert(one.IsPlayer() ? 0 : movers.Count, record);
            }
        }

        if (Told.Count > MostTold)
        {
            Told.Clear();
        }

        if (RuleLog.Due("NewPlaces.Find", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewPlaces.Find", RuleLog.DetailSeconds, $"NewPlaces.Find: {movers.Count} moved");
        }

        return movers;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"NewPlaces.Forget: {Told.Count} place(s)");
        Told.Clear();
    }

    private static ZDO RecordOf(Character one)
    {
        ZNetView view = one == null || one.IsAttached() ? null : one.GetComponent<ZNetView>();
        return RuleLog.Decision("NewPlaces.RecordOf", view == null ? null : view.GetZDO());
    }

    private static bool RunsHere(ZDO record)
    {
        bool runs = record != null && record.IsOwner() &&
                    record.GetConnectionZDOID(ZDOExtraData.ConnectionType.SyncTransform).IsNone();
        return RuleLog.Decision("NewPlaces.RunsHere", runs);
    }
}
