// SteamPost.cs - Packets go to Steam and come from Steam without copies in between (NET-11, NET-13, NET-20).

using System.Collections.Generic;
using System.Diagnostics;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Integrations.Harmony;
using Steamworks;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Packets go to Steam and come from Steam without copies in between (NET-11). The game copies every packet into
///     memory of the system before Steam copies it again. Small messages may go on a lane of their own (NET-13), and a
///     flood of messages is read over several frames (NET-20).
/// </summary>
internal static class SteamPost
{
    private static readonly Dictionary<ZSteamSocket, bool> Lanes = new();
    private static readonly Dictionary<ZSteamSocket, (int Frame, int Read, int Waited)> Reading = new();
    private static readonly Stopwatch Clock = new();
    private static readonly int OwnName = Talk.Name.GetStableHashCode();
    private static int _frame = -1;

    /// <summary>NET-11: has a switch of its own; the other two work inside of it.</summary>
    internal static FeatureUnit Packets { get; } = FeatureUnits.Make("NET-11", Forget,
        new HarmonyPatchPart("NET-11", typeof(SteamSendPatch), "every packet is copied twice",
            "ZSteamSocket.SendQueuedPackages"),
        new HarmonyPatchPart("NET-11", typeof(SteamReceivePatch), "every packet makes garbage", "ZSteamSocket.Recv"));

    /// <summary>NET-13: a lane for small messages; has a switch of its own.</summary>
    internal static FeatureUnit SmallLane { get; } = FeatureUnits.Make("NET-13", Lanes.Clear,
        new ListenerPart("SmallLane", () => RuleLog.Verbose($"SteamPost.SmallLane: {Alone.Count} kind(s)"),
            () => RuleLog.Verbose($"SteamPost.SmallLane: {Lanes.Count} line(s)")));

    /// <summary>NET-20: a flood of messages is read over several frames; belongs to the cheaper receiving.</summary>
    internal static FeatureUnit Share { get; } = FeatureUnits.Make("NET-20b", Reading.Clear,
        new ListenerPart("ReceiveShare", () => RuleLog.Verbose($"SteamPost.Share: {ReceiveShare.UsualMs}ms"),
            () => RuleLog.Verbose($"SteamPost.Share: {Reading.Count} line(s)")));

    /// <summary>Abilities whose messages need no other one; their features add them.</summary>
    internal static HashSet<int> Alone { get; } = new();

    /// <summary>Sends what waits. Returns how many bytes Steam took.</summary>
    internal static int Send(ZSteamSocket socket, Queue<byte[]> waiting)
    {
        int sent = 0;
        bool goesOn = socket.IsConnected();
        while (goesOn && waiting.Count > 0)
        {
            byte[] packet = waiting.Peek();
            int lane = HasLanes(socket) ? LaneRules.Of(packet, OwnName, Alone) : LaneRules.Usual;
            EResult result = SteamCalls.Send(socket, packet, lane);
            goesOn = result == EResult.k_EResultOK;
            if (goesOn)
            {
                waiting.Dequeue();
                sent += packet.Length;
                SmallLane.Counter.Count(lane != LaneRules.Usual);
            }
            else
            {
                ModLog.Verbose($"SteamPost.Send: {result}, {waiting.Count} packet(s) wait");
            }
        }

        Packets.Counter.Count(sent > 0);
        return RuleLog.Decision("SteamPost.Send", sent);
    }

    /// <summary>The next packet of this line; null = nothing, or not in this frame.</summary>
    internal static byte[] Receive(ZSteamSocket socket)
    {
        return RuleLog.Decision("SteamPost.Receive",
            socket.IsConnected() && MayRead(socket) ? SteamCalls.Take(socket) : null);
    }

    private static bool HasLanes(ZSteamSocket socket)
    {
        bool has = false;
        if (LifecycleRules.IsAttached(SmallLane.State) && !Lanes.TryGetValue(socket, out has))
        {
            has = SteamCalls.MakeLanes(socket);
            Lanes[socket] = has;
        }

        return RuleLog.Decision("SteamPost.HasLanes", has);
    }

    private static bool MayRead(ZSteamSocket socket)
    {
        bool may = true;
        if (LifecycleRules.IsAttached(Share.State))
        {
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                Clock.Restart();
            }

            Reading.TryGetValue(socket, out (int Frame, int Read, int Waited) last);
            int read = last.Frame == _frame ? last.Read : 0;
            may = ReceiveShare.MayRead(Clock.Elapsed.TotalMilliseconds, read, last.Waited, SpareTime.Loading);
            Reading[socket] = (_frame, read + (may ? 1 : 0), Waits(last.Waited, may));
            Share.Counter.Count(!may);
        }

        return RuleLog.Decision("SteamPost.MayRead", may);
    }

    private static int Waits(int before, bool may)
    {
        int now = may ? before : before + 1;
        return RuleLog.Decision("SteamPost.Waits", before >= ReceiveShare.MostFrames ? 0 : now);
    }

    private static void Forget()
    {
        ModLog.Verbose($"SteamPost.Forget: {Lanes.Count} line(s)");
        Lanes.Clear();
        Reading.Clear();
    }
}
