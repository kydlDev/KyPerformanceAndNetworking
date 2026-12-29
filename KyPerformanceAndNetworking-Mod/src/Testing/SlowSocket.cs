// SlowSocket.cs - A connection behind a bad line, for tests only (T-302).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing;

/// <summary>
///     A connection behind a bad line, for tests only (T-302). It stands in front of the real one and holds packets in
///     both directions until the line has carried them.
/// </summary>
internal sealed class SlowSocket : ISocket
{
    private readonly Queue<(double At, ZPackage Package)> _coming = new();
    private readonly Queue<(double At, ZPackage Package)> _going = new();
    private readonly LineModel _in;
    private readonly LineModel _out;

    internal SlowSocket(ISocket real, LineModel there, LineModel back)
    {
        (Real, _out, _in) = (real, there, back);
        ModLog.Verbose($"SlowSocket: {there.DelayMs}ms to {real.GetEndPointString()}");
    }

    internal ISocket Real { get; }

    private static double Now => Time.realtimeSinceStartupAsDouble * Units.MsPerSecond;

    public bool IsConnected()
    {
        return Real.IsConnected();
    }

    public void Send(ZPackage pkg)
    {
        _going.Enqueue((_out.ArrivesAt(Now, pkg.Size()), new ZPackage(pkg.GetArray())));
        Pass();
    }

    public ZPackage Recv()
    {
        Pass();
        for (ZPackage one = Real.Recv(); one != null; one = Real.Recv())
        {
            _coming.Enqueue((_in.ArrivesAt(Now, one.Size()), one));
        }

        return _coming.Count > 0 && _coming.Peek().At <= Now ? _coming.Dequeue().Package : null;
    }

    // what still waits here counts as well, so the game holds back as on a real bad line
    public int GetSendQueueSize()
    {
        int waiting = 0;
        foreach ((double _, ZPackage one) in _going)
        {
            waiting += one.Size();
        }

        return Real.GetSendQueueSize() + waiting;
    }

    public int GetCurrentSendRate()
    {
        return Real.GetCurrentSendRate();
    }

    public bool IsHost()
    {
        return Real.IsHost();
    }

    public void Dispose()
    {
        Real.Dispose();
    }

    public bool GotNewData()
    {
        return Real.GotNewData();
    }

    public void Close()
    {
        Real.Close();
    }

    public string GetEndPointString()
    {
        return Real.GetEndPointString();
    }

    public void GetAndResetStats(out int totalSent, out int totalRecv)
    {
        Real.GetAndResetStats(out totalSent, out totalRecv);
    }

    public void GetConnectionQuality(out float localQuality, out float remoteQuality, out int ping,
        out float outByteSec, out float inByteSec)
    {
        Real.GetConnectionQuality(out localQuality, out remoteQuality, out ping, out outByteSec, out inByteSec);
        ping += (int)(_out.DelayMs + _in.DelayMs);
    }

    public ISocket Accept()
    {
        return Real.Accept();
    }

    public int GetHostPort()
    {
        return Real.GetHostPort();
    }

    public bool Flush()
    {
        Pass();
        return Real.Flush();
    }

    public string GetHostName()
    {
        return Real.GetHostName();
    }

    public void VersionMatch()
    {
        Real.VersionMatch();
    }

    private void Pass()
    {
        while (_going.Count > 0 && _going.Peek().At <= Now)
        {
            Real.Send(_going.Dequeue().Package);
        }
    }
}
