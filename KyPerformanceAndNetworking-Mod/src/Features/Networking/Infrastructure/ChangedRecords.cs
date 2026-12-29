// ChangedRecords.cs - Only what changed in a record goes to a side that also has the mod (NET-09).

using System.Linq;
using System.Runtime.CompilerServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Only what changed in a record goes to a side that also has the mod (NET-09). The game sends a whole record for
///     every step of a creature. The other side puts the whole message together again, byte for byte, and hands it to
///     the game, so everything behind it, other mods too, works as always.
/// </summary>
internal static class ChangedRecords
{
    internal const string Ability = "change-1";
    private const byte Data = 0;
    private const byte NewStart = 1;

    private static ConditionalWeakTable<ZRpc, RecordLine> _out = new();
    private static ConditionalWeakTable<ZRpc, RecordLine> _in = new();

    // the order in which the other side reads it
    private static void Write(ZPackage package, byte start, byte[] whole, byte[] small, byte[] packed)
    {
        package.Write(Data);
        package.Write(start);
        package.Write(whole.Length);
        package.Write(Packing.Check(whole));
        package.Write(packed == null ? 0 : small.Length);
        package.Write(packed == null ? 0u : Packing.Check(small));
        package.Write(packed ?? small);

        if (RuleLog.Due("ChangedRecords.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedRecords.Write", RuleLog.DetailSeconds, $"ChangedRecords.Write: {whole.Length} " +
                                                                         $"bytes, packed={packed != null}");
        }
    }

    // a crossplay connection packs by itself
    private static byte[] Pack(ZNetPeer peer, byte[] small)
    {
        return RuleLog.Decision("ChangedRecords.Pack",
            SteamLine.Of(peer.m_socket) == null ? null : Packing.Pack(small));
    }

    // expected outcome: null when the other side cannot take them, or they are too many
    private static byte[] BytesFor(ZNetPeer peer, ZPackage records)
    {
        bool may = Talk.Has(peer, Ability) && records.Size() <= Packing.Most;
        return RuleLog.Decision("ChangedRecords.BytesFor", may ? records.GetArray() : null);
    }

    /// <summary>Expected outcome: true when the records are on their way.</summary>
    internal static bool TrySend(ZNetPeer peer, ZPackage records)
    {
        byte[] whole = BytesFor(peer, records);
        RecordLine line = _out.GetOrCreateValue(peer.m_rpc);
        byte[] small = whole == null ? null : line.Memory.Shrink(whole);
        byte[] packed = small == null ? null : Pack(peer, small);
        byte[] ready = packed ?? small;
        bool sent = ready != null && ready.Length <= Packing.MostPacked;
        if (sent)
        {
            Talk.Send(peer, Ability, package => Write(package, line.Start, whole, small, packed));
            line.Memory.Commit();
        }

        SendingUnits.Changed.Counter.Count(sent);
        if (RuleLog.Due("ChangedRecords.TrySend", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedRecords.TrySend", RuleLog.DetailSeconds, $"ChangedRecords.TrySend: " +
                                                                           $"{records.Size()} bytes, changes " +
                                                                           $"{small?.Length}, packed " +
                                                                           $"{packed?.Length}, sent={sent}");
        }

        return sent;
    }

    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        byte kind = package.ReadByte();
        byte start = package.ReadByte();
        if (kind == NewStart)
        {
            Restart(peer, start);
        }
        else if (_in.GetOrCreateValue(peer.m_rpc).Follow(start))
        {
            Read(peer, package);
        }
        else
        {
            // the new start was asked for already
        }

        if (RuleLog.Due("ChangedRecords.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedRecords.Take", RuleLog.DetailSeconds, $"ChangedRecords.Take: kind {kind}, start " +
                                                                        $"{start}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ChangedRecords.Forget: connections known={_out != null}");
        _out = new ConditionalWeakTable<ZRpc, RecordLine>();
        _in = new ConditionalWeakTable<ZRpc, RecordLine>();
    }

    private static void Read(ZNetPeer peer, ZPackage package)
    {
        RecordLine line = _in.GetOrCreateValue(peer.m_rpc);
        int size = package.ReadInt();
        uint check = package.ReadUInt();
        int smallSize = package.ReadInt();
        uint smallCheck = package.ReadUInt();
        byte[] small = package.ReadByteArray();
        bool right = smallSize == 0 || Packing.TryUnpack(small, smallSize, smallCheck, out small);
        byte[] whole = right ? line.Memory.Expand(small, size, check) : null;
        if (whole != null)
        {
            line.Memory.Commit();
            PackedRecords.HandOver(peer, whole);
        }
        else
        {
            byte start = line.Start;
            line.Break();
            Talk.Send(peer, Ability, answer =>
            {
                answer.Write(NewStart);
                answer.Write(start);
            });
            ModLog.Info($"Changes of {peer.m_playerName} could not be read, whole records are asked for.");
        }

        if (RuleLog.Due("ChangedRecords.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedRecords.Read", RuleLog.DetailSeconds, $"ChangedRecords.Read: {size} bytes, " +
                                                                        $"right={whole != null}");
        }
    }

    // what was sent since the last start may be missing over there
    private static void Restart(ZNetPeer peer, byte start)
    {
        RecordLine line = _out.GetOrCreateValue(peer.m_rpc);
        var sent = line.Memory.Known.Select(one => new ZDOID(one.User, one.Id)).ToList();
        if (line.Restart(start))
        {
            sent.ForEach(record => ZDOMan.instance.ForceSendZDO(peer.m_uid, record));
        }

        ModLog.Info($"{peer.m_playerName} asks for whole records, {sent.Count} go again.");
    }
}
