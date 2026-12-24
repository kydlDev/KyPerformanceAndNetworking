// CatchUpLimit.cs - Sets how many physics steps one frame may make up for, and puts it back (SIM-25).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.SlowFrames.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;

/// <summary>
///     Sets how many physics steps one frame may make up for, and puts it back (SIM-25). Never on a server: its world
///     clock advances by physics steps, so it would run slow for everybody.
/// </summary>
internal static class CatchUpLimit
{
    private const int Steps = 3;
    private const double MsPerSecond = 1000d;
    private static readonly PhysicsBrake Brake = new();
    private static float _gameLimit;

    internal static void Frame()
    {
        bool before = Brake.IsOn;
        bool allowed = ZNet.instance != null && !ZNet.instance.IsServer() && !SpareTime.Loading;
        bool now = Brake.Frame(Time.unscaledDeltaTime * MsPerSecond, allowed);
        if (now != before)
        {
            Set(now);
        }

        if (RuleLog.Due("CatchUpLimit.Frame", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CatchUpLimit.Frame", RuleLog.DetailSeconds, $"CatchUpLimit.Frame: allowed={allowed}, " +
                                                                       $"on={now}");
        }
    }

    internal static void Forget()
    {
        if (Brake.IsOn)
        {
            Set(false);
        }

        ModLog.Verbose($"CatchUpLimit.Forget: longest step is {Time.maximumDeltaTime:0.000}s");
        Brake.Clear();
    }

    private static void Set(bool on)
    {
        if (on)
        {
            _gameLimit = Time.maximumDeltaTime;
        }

        Time.maximumDeltaTime = on ? Time.fixedDeltaTime * Steps : _gameLimit;
        SlowFramesFeature.Brake.Counter.Count(on);
        ModLog.Info($"Physics brake {(on ? "on: many slow frames in a row" : "off")}, longest step " +
                    $"{Time.maximumDeltaTime:0.000} s");
    }
}
