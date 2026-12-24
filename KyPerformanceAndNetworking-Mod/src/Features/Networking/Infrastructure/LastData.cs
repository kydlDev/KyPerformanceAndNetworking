// LastData.cs - A player who leaves sends everything first and waits until it has arrived (NET-16).

using System;
using System.Diagnostics;
using System.Threading;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     A player who leaves sends everything first and waits until it has arrived (NET-16). The game stops sending when
///     8 KB wait, gives the connection a tenth of a second and closes it, so the last thing put into a chest can be
///     lost. The connection works on its own thread, so this may wait in one place.
/// </summary>
internal static class LastData
{
    private const int PauseMs = 5;
    private const double Noticed = 1d;

    private static readonly Action<ZDOMan> SendDestroyed =
        AccessTools.MethodDelegate<Action<ZDOMan>>(AccessTools.Method(typeof(ZDOMan), "SendDestroyed"));

    private static readonly Action<ZDOMan> SendRecords =
        AccessTools.MethodDelegate<Action<ZDOMan>>(AccessTools.Method(typeof(ZDOMan), "FlushClientObjects"));

    /// <summary>Expected outcome: true when the server has everything.</summary>
    internal static bool Finish(ZNet net)
    {
        ZNetPeer server = net.IsServer() ? null : net.GetServerPeer();
        ZSteamSocket line = server == null ? null : SteamLine.Of(server.m_socket);
        bool arrived = line != null && line.IsConnected() && Wait(server, line);
        ModLog.Verbose($"LastData.Finish: a line to a server={line != null}, returns {arrived}");
        return arrived;
    }

    private static bool Wait(ZNetPeer server, ZSteamSocket line)
    {
        var wait = new LeaveWait();
        Stopwatch clock = Stopwatch.StartNew();
        SendDestroyed(ZDOMan.instance);
        SendRecords(ZDOMan.instance);
        line.Flush();
        int bytes = SendWindow.RealQueue(server.m_socket);
        while (line.IsConnected() && wait.GoesOn(bytes, clock.Elapsed.TotalSeconds))
        {
            Thread.Sleep(PauseMs);
            SendRecords(ZDOMan.instance);
            line.Flush();
            bytes = SendWindow.RealQueue(server.m_socket);
        }

        double seconds = clock.Elapsed.TotalSeconds;
        if (seconds > Noticed)
        {
            ModLog.Info($"Waited {seconds:0.0} s until the server had the last data, {bytes} bytes are missing");
        }

        ModLog.Verbose($"LastData.Wait: {seconds:0.000}s, {bytes} bytes left");
        return bytes == 0;
    }
}
