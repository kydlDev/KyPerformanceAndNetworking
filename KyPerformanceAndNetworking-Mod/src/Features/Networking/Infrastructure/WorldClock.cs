// WorldClock.cs - The world's time neither falls behind nor jumps (NET-21).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The world's time neither falls behind nor jumps (NET-21). Waves, ships, stations and sleep follow it. The server
///     adds what the engine left out in slow frames, players spread small corrections over two seconds.
/// </summary>
internal static class WorldClock
{
    private static readonly ClockEase Ease = new();

    /// <summary>Once a frame. Only a server with players: alone, the game's own time is as good as any.</summary>
    internal static void AddLost(float now)
    {
        ZNet net = ZNet.instance;
        double lost = net != null && net.IsServer() && net.GetPeers().Count > 0
            ? LostTime.Of(Time.unscaledDeltaTime, Time.deltaTime, Time.timeScale)
            : 0d;
        if (lost > 0d)
        {
            net.SetNetTime(net.GetTimeSeconds() + lost);
        }

        NetworkingFeature.Clock.Counter.Count(lost > 0d);
        if (RuleLog.Due("WorldClock.AddLost", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorldClock.AddLost", RuleLog.DetailSeconds, $"WorldClock.AddLost: at {now:0}s, " +
                                                                       $"{lost:0.000}s");
        }
    }

    /// <summary>Expected outcome: the time that this PC takes over at once.</summary>
    internal static double Heard(double server, double own)
    {
        return RuleLog.Decision("WorldClock.Heard", own + Ease.Heard(server, own));
    }

    internal static double Step(float seconds)
    {
        return RuleLog.Decision("WorldClock.Step", ZNet.instance.IsServer() ? 0d : Ease.Step(seconds));
    }

    internal static void Forget()
    {
        ModLog.Verbose($"WorldClock.Forget: world={ZNet.instance != null}");
        Ease.Clear();
    }
}
