// FastPlaces.cs - A place, turn and speed as a small message, and how a figure gets them (NET-12).

// kydl:read-only-observer - it passes on where a figure is; the game of its owner moves it.

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>A place, turn and speed as a small message, and how a figure gets them (NET-12).</summary>
internal static class FastPlaces
{
    private static readonly AccessTools.FieldRef<ZDO, Vector3> TurnOf =
        AccessTools.FieldRefAccess<ZDO, Vector3>("m_rotation");

    private static readonly AccessTools.FieldRef<ZSyncTransform, uint> SeenBy =
        AccessTools.FieldRefAccess<ZSyncTransform, uint>("m_posRevision");

    /// <summary>None of this counts as a change of the record, so it is never sent on as one and never saved as
    /// one.</summary>
    internal static void Show(ZDO record, FastPlace spot)
    {
        record.InternalSetPosition(spot.Place);
        TurnOf(record) = spot.Turn;
        ZDOExtraData.Set(record.m_uid, ZDOVars.s_velHash, spot.Speed);
        ZNetView thing = ZNetScene.instance == null ? null : ZNetScene.instance.FindInstance(record);
        if (thing != null && thing.TryGetComponent(out ZSyncTransform sync))
        {
            // the figure guesses on from the newest place and not from the time of the last record
            SeenBy(sync) = uint.MaxValue;
        }

        if (RuleLog.Due("FastPlaces.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastPlaces.Show", RuleLog.DetailSeconds, $"FastPlaces.Show: here={thing != null}");
        }
    }

    internal static void Write(ZPackage package, List<(ZDO Record, uint Data)> news)
    {
        package.Write((byte)news.Count);
        foreach ((ZDO record, uint data) in news)
        {
            Vector3 turn = TurnOf(record);
            Vector3 speed = record.GetVec3(ZDOVars.s_velHash, Vector3.zero);
            package.Write(record.m_uid);
            package.Write(record.OwnerRevision);
            package.Write(data);
            package.Write(record.GetPosition());
            package.Write(SmallNumbers.Angle(turn.x));
            package.Write(SmallNumbers.Angle(turn.y));
            package.Write(SmallNumbers.Angle(turn.z));
            package.Write((ushort)SmallNumbers.Speed(speed.x));
            package.Write((ushort)SmallNumbers.Speed(speed.y));
            package.Write((ushort)SmallNumbers.Speed(speed.z));
        }

        if (RuleLog.Due("FastPlaces.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastPlaces.Write", RuleLog.DetailSeconds, $"FastPlaces.Write: {news.Count} in " +
                                                                   $"{package.Size()} bytes");
        }
    }

    internal static FastPlace Read(ZPackage package)
    {
        var spot = new FastPlace
        {
            Place = package.ReadVector3(),
            Turn = new Vector3(SmallNumbers.Angle(package.ReadUShort()), SmallNumbers.Angle(package.ReadUShort()),
                SmallNumbers.Angle(package.ReadUShort())),
            Speed = new Vector3(SmallNumbers.Speed((short)package.ReadUShort()),
                SmallNumbers.Speed((short)package.ReadUShort()), SmallNumbers.Speed((short)package.ReadUShort()))
        };
        if (RuleLog.Due("FastPlaces.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastPlaces.Read", RuleLog.DetailSeconds, $"FastPlaces.Read: {spot.Place}");
        }

        return spot;
    }
}
