// PackedRecords.cs - Records go packed to a side that also has the mod (NET-10).

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Records go packed to a side that also has the mod (NET-10). They name the same fields again and again, so they
///     shrink well. The order of all messages stays, because a pack goes the same way in the same moment. A crossplay
///     connection packs by itself.
/// </summary>
internal static class PackedRecords
{
    internal const string Ability = "pack-1";

    /// <summary>The game's name for a message with records.</summary>
    internal const string Records = "ZDOData";

    private static readonly Action<ZDOMan, ZRpc, ZPackage> Receive =
        AccessTools.MethodDelegate<Action<ZDOMan, ZRpc, ZPackage>>(AccessTools.Method(typeof(ZDOMan), "RPC_ZDOData"));

    // the game reads a message at once and keeps nothing of it
    private static readonly ZPackage Taken = new();

    private static ConditionalWeakTable<ZRpc, PackingPays> _pays = new();

    /// <summary>The size of the last records before they were packed, in bytes.</summary>
    internal static int LastSize { get; set; }

    private static bool MayPack(ZNetPeer peer, PackingPays pays, double now)
    {
        bool may = peer != null && Talk.Has(peer, Ability) && pays.MayTry(now) &&
                   SteamLine.Of(peer.m_socket) != null;
        return RuleLog.Decision("PackedRecords.MayPack", may);
    }

    /// <summary>Expected outcome: true when the records are on their way as a pack.</summary>
    internal static bool TrySend(ZRpc side, ZPackage records)
    {
        LastSize = records.Size();
        ZNetPeer peer = ZNet.instance.GetPeers().FirstOrDefault(one => one.m_rpc == side);
        PackingPays pays = _pays.GetOrCreateValue(side);
        double now = Time.realtimeSinceStartupAsDouble;
        bool may = records.Size() >= Packing.Least && MayPack(peer, pays, now);
        byte[] packed = null;
        bool changes = peer != null && LifecycleRules.IsAttached(SendingUnits.Changed.State) &&
                       ChangedRecords.TrySend(peer, records);
        if (may && !changes)
        {
            byte[] data = records.GetArray();
            packed = Packing.Pack(data);
            pays.Tried(packed != null, now);
            if (packed != null)
            {
                Talk.Send(peer, Ability, package =>
                {
                    package.Write(data.Length);
                    package.Write(Packing.Check(data));
                    package.Write(packed);
                });
            }
        }

        bool sent = changes || packed != null;
        SendingUnits.Packed.Counter.Count(sent);
        if (RuleLog.Due("PackedRecords.TrySend", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PackedRecords.TrySend", RuleLog.DetailSeconds, $"PackedRecords.TrySend: {records.Size()} " +
                                                                          $"bytes, may={may}, packed to " +
                                                                          $"{packed?.Length}");
        }

        return sent;
    }

    /// <summary>Gives a whole message to the game, as if it had come the usual way.</summary>
    internal static void HandOver(ZNetPeer peer, byte[] data)
    {
        Taken.Load(data);
        Receive(ZDOMan.instance, peer.m_rpc, Taken);
        if (RuleLog.Due("PackedRecords.HandOver", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PackedRecords.HandOver", RuleLog.DetailSeconds,
                $"PackedRecords.HandOver: {data.Length} bytes");
        }
    }

    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        int size = package.ReadInt();
        uint check = package.ReadUInt();
        bool right = Packing.TryUnpack(package.ReadByteArray(), size, check, out byte[] data);
        if (right)
        {
            HandOver(peer, data);
        }
        else
        {
            ModLog.Warn($"A pack of {peer.m_playerName} with {size} bytes was broken and is not used.");
        }

        if (RuleLog.Due("PackedRecords.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PackedRecords.Take", RuleLog.DetailSeconds, $"PackedRecords.Take: {size} bytes, " +
                                                                       $"right={right}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PackedRecords.Forget: connections known={_pays != null}");
        _pays = new ConditionalWeakTable<ZRpc, PackingPays>();
    }
}
