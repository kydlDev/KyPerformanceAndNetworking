// EncodeOnce.cs - The server turns a record into bytes once and sends them to every player who needs it (NET-08).

using System.IO;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>The server turns a record into bytes once and sends them to every player who needs it (NET-08).</summary>
internal static class EncodeOnce
{
    // with one player nothing can be used again
    private const int Several = 2;

    private static readonly AccessTools.FieldRef<ZPackage, BinaryWriter> Writer =
        AccessTools.FieldRefAccess<ZPackage, BinaryWriter>("m_writer");

    private static readonly EncodedRecords<ZDOID> Kept = new();

    /// <summary>Are there bytes for this revision? Expected outcome: true when they are in the package now.</summary>
    internal static bool Use(ZDO record, ZPackage package)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        bool known = IsShared() && package.Size() == 0 &&
                     Kept.TryGet(record.m_uid, record.DataRevision, now, out byte[] bytes) && Write(package, bytes);
        NetworkingFeature.Encoding.Counter.Count(!known);
        if (RuleLog.Due("EncodeOnce.Use", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodeOnce.Use", RuleLog.DetailSeconds, $"EncodeOnce.Use: returns {known}");
        }

        return known;
    }

    /// <summary>The game wrote the record itself: keep it, or in check mode compare it.</summary>
    internal static void Keep(ZDO record, ZPackage package)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        byte[] bytes = IsShared() ? package.GetArray() : null;
        bool old = false;
        if (bytes != null)
        {
            old = Kept.TryGet(record.m_uid, record.DataRevision, now, out byte[] before);
            if (old && CheckMode.CanCompare(NetworkingFeature.Encoding, true))
            {
                NetworkingFeature.Encoding.Compare(before.SequenceEqual(bytes),
                    $"prefab {record.GetPrefab()}, revision {record.DataRevision}, {bytes.Length} bytes");
            }

            if (!old)
            {
                Kept.Keep(record.m_uid, record.DataRevision, bytes, now);
            }
        }

        if (RuleLog.Due("EncodeOnce.Keep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodeOnce.Keep", RuleLog.DetailSeconds, $"EncodeOnce.Keep: kept already={old}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"EncodeOnce.Forget: {Kept.Count} record(s)");
        Kept.Clear();
    }

    private static bool IsShared()
    {
        bool result = ZNet.instance.IsServer() && ZNet.instance.GetPeers().Count >= Several;
        return RuleLog.Decision("EncodeOnce.IsShared", result);
    }

    private static bool Write(ZPackage package, byte[] bytes)
    {
        Writer(package).Write(bytes);
        if (RuleLog.Due("EncodeOnce.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodeOnce.Write", RuleLog.DetailSeconds, $"EncodeOnce.Write: {bytes.Length}B");
        }

        return bytes.Length > 0;
    }
}
