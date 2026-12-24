// FrameWatch.cs - Asks the engine how long each part of a frame took (FND-09).

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>Asks the engine how long each part of a frame took (FND-09).</summary>
internal static class FrameWatch
{
    private const double MsPerSecond = 1000d;

    private static readonly FrameTiming[] Times = new FrameTiming[1];
    private static readonly FrameJudge Judge = new();
    private static int _collections;
    private static double _usualMs = 16d;

    /// <summary>What sets the frame rate of this PC.</summary>
    internal static FrameLimit Limit => Judge.Answer;

    internal static void Frame(float now)
    {
        FrameTimingManager.CaptureFrameTimings();
        bool known = FrameTimingManager.GetLatestTimings(1, Times) > 0;
        FrameTiming time = known ? Times[0] : default;
        double frameMs = Time.unscaledDeltaTime * MsPerSecond;
        int collections = GC.CollectionCount(0);
        FrameLimit vote = FrameJudge.Vote(time.cpuFrameTime,
            Math.Max(0d, time.cpuMainThreadFrameTime - time.cpuMainThreadPresentWaitTime),
            time.cpuRenderThreadFrameTime, time.gpuFrameTime);
        Judge.Add(now, vote, collections != _collections, frameMs / _usualMs);
        _collections = collections;
        _usualMs += (Math.Min(frameMs, _usualMs * 2d) - _usualMs) * 0.05d;
        if (RuleLog.Due("FrameWatch.Frame", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameWatch.Frame", RuleLog.DetailSeconds,
                $"FrameWatch.Frame: times known={known}, usual {_usualMs:0.0}ms, limit {Limit}");
        }
    }

    internal static string Text()
    {
        string text = Limit switch
        {
            FrameLimit.MainThread => "the game's calculations set the frame rate",
            FrameLimit.RenderThread => "sending the picture to the graphics card sets the frame rate",
            FrameLimit.GraphicsCard => "the graphics card sets the frame rate",
            FrameLimit.FrameCap => "screen sync or a frame limit sets the frame rate",
            FrameLimit.GarbageCollection => "collecting unused memory sets the frame rate",
            _ => "what sets the frame rate is not known"
        };
        ModLog.Verbose($"FrameWatch.Text: {text}");
        return text;
    }
}
