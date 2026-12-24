// LineReport.cs - One line per connection for the status command: numbers only, no names (FND-08).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>One line per connection for the status command: numbers only, no names (FND-08).</summary>
internal static class LineReport
{
    private const double BytesPerKilobyte = 1024d;

    internal static IReadOnlyList<string> Lines()
    {
        List<ZNetPeer> peers = ZNet.instance == null ? new List<ZNetPeer>() : ZNet.instance.GetPeers();
        List<string> lines = peers.Select((peer, index) => Text(index + 1, peer)).ToList();
        ModLog.Verbose($"LineReport.Lines: returns {lines.Count} line(s)");
        return lines;
    }

    private static string Text(int number, ZNetPeer peer)
    {
        LineEstimate line = SendWindow.LineOf(peer.m_socket);
        int waiting = SendWindow.RealQueue(peer.m_socket);
        string text = line == null
            ? $"connection {number}: {waiting} B on their way, no readings (crossplay or just joined)"
            : $"connection {number}: lowest delay {line.LowestPing} ms, sending {line.Sending / BytesPerKilobyte:0} " +
              $"KB/s of {line.Share / BytesPerKilobyte:0}, {waiting} B on their way, window " +
              $"{line.Window / BytesPerKilobyte:0} KB, trouble={line.Trouble}";
        ModLog.Verbose($"LineReport.Text: {text}");
        return text;
    }
}
