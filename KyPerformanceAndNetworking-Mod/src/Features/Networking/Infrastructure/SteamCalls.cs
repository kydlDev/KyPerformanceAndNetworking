// SteamCalls.cs - The only calls to Steam itself: how a connection is doing, and how fast it may send (NET-03, NET-04).

using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using Steamworks;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The only calls to Steam itself (NET-03, NET-04), through the library the game has loaded. The game gives every
///     connection a floor equal to its ceiling, 150 KB per second; the speed set here follows the line, which is looked
///     at four times a second. A dedicated server has its own set of Steam calls.
/// </summary>
internal static class SteamCalls
{
    private const double UsPerMs = 1000d;

    // Steam knows them, the library of the game has no names for them yet (steamnetworkingtypes.h); a Steam that does
    // not know them says no, and nothing changes
    private const ESteamNetworkingConfigValue ReceiveBytes = (ESteamNetworkingConfigValue)47;
    private const ESteamNetworkingConfigValue ReceiveMessages = (ESteamNetworkingConfigValue)48;
    private const int MostMessages = 8000;

    // a line in trouble is named this often
    private const double TroubleSeconds = 15d;
    private static double _troubleNext;

    private static readonly AccessTools.FieldRef<ZSteamSocket, HSteamNetConnection> Handle =
        AccessTools.FieldRefAccess<ZSteamSocket, HSteamNetConnection>("m_con");

    private static readonly IntPtr[] Came = new IntPtr[1];

    private static bool Dedicated => ZNet.instance != null && ZNet.instance.IsDedicated();

    /// <summary>Gives the line a new reading. Expected outcome: false when Steam says nothing about it.</summary>
    internal static bool Read(ZSteamSocket socket, LineEstimate line, double now)
    {
        SteamNetConnectionRealTimeStatus_t status = default;
        SteamNetConnectionRealTimeLaneStatus_t lanes = default;
        HSteamNetConnection connection = Handle(socket);
        EResult result = Dedicated
            ? SteamGameServerNetworkingSockets.GetConnectionRealTimeStatus(connection, ref status, 0, ref lanes)
            : SteamNetworkingSockets.GetConnectionRealTimeStatus(connection, ref status, 0, ref lanes);
        bool known = result == EResult.k_EResultOK;
        if (known)
        {
            line.Sending = status.m_flOutBytesPerSec;
            line.Read(now, status.m_nPing,
                Math.Min(Known(status.m_flConnectionQualityLocal), Known(status.m_flConnectionQualityRemote)),
                (long)status.m_usecQueueTime / UsPerMs);
            if (line.Trouble && now >= _troubleNext)
            {
                _troubleNext = now + TroubleSeconds;
                ModLog.Info($"A line gets less: delay {status.m_nPing} ms (lowest {line.LowestPing}), arrives " +
                            $"{status.m_flConnectionQualityLocal:0.00} / {status.m_flConnectionQualityRemote:0.00}, " +
                            $"waits {(long)status.m_usecQueueTime / UsPerMs:0} ms, window {line.Window} B");
            }
        }

        if (RuleLog.Due("SteamCalls.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SteamCalls.Read", RuleLog.DetailSeconds,
                $"SteamCalls.Read: {result}, ping={status.m_nPing}ms, out={status.m_flOutBytesPerSec:0}B/s, " +
                $"queue={(long)status.m_usecQueueTime / UsPerMs:0}ms, returns {known}");
        }

        return known;
    }

    /// <summary>
    ///     Steam may let more wait on this connection than its own half a megabyte, and may keep more until the game
    ///     has read it: what does not fit there is lost and has to be sent again (NET-03). Expected outcome: true when
    ///     more can be sent at once.
    /// </summary>
    internal static bool GiveRoom(ZSteamSocket socket)
    {
        const ESteamNetworkingConfigValue Send = ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendBufferSize;
        bool sends = Set(socket, Send, SendRules.SteamBuffer);
        bool keeps = Set(socket, ReceiveBytes, SendRules.SteamBuffer) && Set(socket, ReceiveMessages, MostMessages);
        ModLog.Info($"Steam's buffer is {SendRules.SteamBuffer} B: to send {sends}, to receive {keeps}");
        return RuleLog.Decision("SteamCalls.GiveRoom", sends);
    }

    /// <summary>Floor and ceiling of one connection's speed. Expected outcome: true when Steam took both.</summary>
    internal static bool SetRate(ZSteamSocket socket, int bytesPerSecond)
    {
        // the floor goes down first, so it is never above the ceiling
        const ESteamNetworkingConfigValue Floor = ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin;
        const ESteamNetworkingConfigValue Ceiling = ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax;
        bool set = Set(socket, Floor, SendRules.CarefulRate) && Set(socket, Ceiling, bytesPerSecond) &&
                   Set(socket, Floor, bytesPerSecond);
        if (RuleLog.Due("SteamCalls.SetRate", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SteamCalls.SetRate", RuleLog.DetailSeconds,
                $"SteamCalls.SetRate: {bytesPerSecond}B/s, returns {set}");
        }

        return set;
    }

    /// <summary>One packet that may get lost and that Steam throws away rather than letting it wait (NET-12).</summary>
    internal static bool SendFast(ZSteamSocket socket, byte[] data)
    {
        // not collected, and dropped when the line is full; without the bit for reliable it is not sent again
        const int NoNagle = 1, NoDelay = 4;
        const int Fast = NoNagle | NoDelay;
        var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
        EResult result;
        try
        {
            IntPtr at = pinned.AddrOfPinnedObject();
            HSteamNetConnection line = Handle(socket);
            uint size = (uint)data.Length;
            result = Dedicated
                ? SteamGameServerNetworkingSockets.SendMessageToConnection(line, at, size, Fast, out _)
                : SteamNetworkingSockets.SendMessageToConnection(line, at, size, Fast, out _);
        }
        finally
        {
            pinned.Free();
        }

        if (RuleLog.Due("SteamCalls.SendFast", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SteamCalls.SendFast", RuleLog.DetailSeconds, $"SteamCalls.SendFast: {data.Length} bytes, " +
                                                                        $"{result}");
        }

        return result == EResult.k_EResultOK;
    }

    /// <summary>One packet, straight from the list of the game (NET-11), on this lane (NET-13).</summary>
    internal static EResult Send(ZSteamSocket socket, byte[] data, int lane)
    {
        const int Reliable = 8;
        EResult result;
        if (lane != 0)
        {
            result = SendOnLane(Handle(socket), data, (ushort)lane, Reliable);
        }
        else
        {
            var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                IntPtr at = pinned.AddrOfPinnedObject();
                result = Dedicated
                    ? SteamGameServerNetworkingSockets.SendMessageToConnection(Handle(socket), at, (uint)data.Length,
                        Reliable, out _)
                    : SteamNetworkingSockets.SendMessageToConnection(Handle(socket), at, (uint)data.Length, Reliable,
                        out _);
            }
            finally
            {
                pinned.Free();
            }
        }

        return RuleLog.Decision("SteamCalls.Send", result);
    }

    /// <summary>The next packet that came in; null when there is none (NET-11).</summary>
    internal static byte[] Take(ZSteamSocket socket)
    {
        // the first two entries of a message of Steam: where the content is, and how long
        const int SizeAt = 8;
        int count = Dedicated
            ? SteamGameServerNetworkingSockets.ReceiveMessagesOnConnection(Handle(socket), Came, 1)
            : SteamNetworkingSockets.ReceiveMessagesOnConnection(Handle(socket), Came, 1);
        byte[] content = null;
        if (count == 1)
        {
            content = new byte[Marshal.ReadInt32(Came[0], SizeAt)];
            Marshal.Copy(Marshal.ReadIntPtr(Came[0]), content, 0, content.Length);
            SteamNetworkingMessage_t.Release(Came[0]);
        }

        return RuleLog.Decision("SteamCalls.Take", content);
    }

    /// <summary>
    ///     Two lanes on this line: the second one goes first (NET-13). Expected outcome: false when Steam does not know
    ///     them, then everything goes the usual way.
    /// </summary>
    internal static bool MakeLanes(ZSteamSocket socket)
    {
        int[] order = { 1, 0 };
        ushort[] weights = { 1, 1 };
        EResult result = MakeLanes(Sockets(), Handle(socket).m_HSteamNetConnection, order.Length, order, weights);
        ModLog.Info($"A line gets two lanes: {result}");
        return RuleLog.Decision("SteamCalls.MakeLanes", result == EResult.k_EResultOK);
    }

    // the library of the game hands the messages themselves over where Steam wants their addresses, so it is asked
    // directly
    private static EResult SendOnLane(HSteamNetConnection line, byte[] data, ushort lane, int flags)
    {
        IntPtr at = Dedicated
            ? SteamGameServerNetworkingUtils.AllocateMessage(data.Length)
            : SteamNetworkingUtils.AllocateMessage(data.Length);
        SteamNetworkingMessage_t message = Marshal.PtrToStructure<SteamNetworkingMessage_t>(at);
        Marshal.Copy(data, 0, message.m_pData, data.Length);
        message.m_conn = line;
        message.m_nFlags = flags;
        message.m_idxLane = lane;
        Marshal.StructureToPtr(message, at, false);
        long[] answers = new long[1];
        SendMessages(Sockets(), 1, new[] { at }, answers);

        // a number of the message, or an error below zero
        return RuleLog.Decision("SteamCalls.SendOnLane",
            answers[0] > 0L ? EResult.k_EResultOK : (EResult)(int)-answers[0]);
    }

    private static IntPtr Sockets()
    {
        string context = Dedicated ? "Steamworks.CSteamGameServerAPIContext" : "Steamworks.CSteamAPIContext";
        return RuleLog.Decision("SteamCalls.Sockets",
            (IntPtr)AccessTools.Method(AccessTools.TypeByName(context), "GetSteamNetworkingSocket" +
                                                                        "s").Invoke(null, null));
    }

    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_ConfigureConnectionLanes",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern EResult MakeLanes(IntPtr sockets, uint line, int count, int[] order, ushort[] weights);

    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_SendMessages",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern void SendMessages(IntPtr sockets, int count, IntPtr[] messages, long[] answers);

    // Steam says -1 as long as it does not know
    private static float Known(float quality)
    {
        return RuleLog.Decision("SteamCalls.Known", quality < 0f ? 1f : quality);
    }

    private static bool Set(ZSteamSocket socket, ESteamNetworkingConfigValue what, int value)
    {
        const ESteamNetworkingConfigScope Scope = ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Connection;
        const ESteamNetworkingConfigDataType Kind = ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32;
        var target = new IntPtr(Handle(socket).m_HSteamNetConnection);
        var pinned = GCHandle.Alloc(value, GCHandleType.Pinned);
        bool set;
        try
        {
            IntPtr at = pinned.AddrOfPinnedObject();
            set = Dedicated
                ? SteamGameServerNetworkingUtils.SetConfigValue(what, Scope, target, Kind, at)
                : SteamNetworkingUtils.SetConfigValue(what, Scope, target, Kind, at);
        }
        finally
        {
            pinned.Free();
        }

        if (RuleLog.Due("SteamCalls.Set", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SteamCalls.Set", RuleLog.DetailSeconds, $"SteamCalls.Set: {what}={value}, returns {set}");
        }

        return set;
    }
}
