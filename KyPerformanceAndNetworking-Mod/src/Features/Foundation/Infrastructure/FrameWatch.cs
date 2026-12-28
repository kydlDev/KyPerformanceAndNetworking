// FrameWatch.cs - What sets the frame rate of this PC? (FND-09)

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>What sets the frame rate of this PC (FND-09)?</summary>
internal static class FrameWatch
{
    private const double NewShare = 0.05d;
    private const double MsPerSecond = 1000d;

    private static readonly FrameJudge Judge = new();
    private static int _collections;
    private static float _nextLook;
    private static FrameLimit _side;
    private static double _usualMs = 16d;

    /// <summary>What sets the frame rate of this PC.</summary>
    internal static FrameLimit Limit => Judge.Answer;

    internal static void Frame(float now)
    {
        double frameMs = Time.unscaledDeltaTime * MsPerSecond;
        int collections = GC.CollectionCount(0);

        // the engine's own times of a frame are never known in this game, and asking for them makes every frame longer;
        // screen sync and the frame limit are settings, and Windows knows how much of a second the main thread worked
        if (now >= _nextLook)
        {
            _nextLook = now + 1f;
            _side = FrameJudge.FromShare(ThreadWork.Share());
        }

        FrameLimit vote = AtCap(frameMs) ? FrameLimit.FrameCap : _side;
        Judge.Add(now, vote, collections != _collections, frameMs / _usualMs);
        _collections = collections;
        _usualMs += (Math.Min(frameMs, _usualMs * Units.Twice) - _usualMs) * NewShare;
        if (RuleLog.Due("FrameWatch.Frame", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameWatch.Frame", RuleLog.DetailSeconds,
                $"FrameWatch.Frame: collections {collections}, usual {_usualMs:0.0}ms, limit {Limit}");
        }
    }

    /// <summary>Is a frame of this length as short as screen sync or the frame limit allows?</summary>
    internal static bool AtCap(double frameMs)
    {
        double cap = FrameCap.Ms(QualitySettings.vSyncCount, Screen.currentResolution.refreshRateRatio.value,
            UnityEngine.Application.targetFrameRate);
        return RuleLog.Decision("FrameWatch.AtCap", FrameCap.Holds(frameMs, cap));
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
            FrameLimit.Picture => "drawing the picture sets the frame rate, not the game's calculations",
            _ => "what sets the frame rate is not known"
        };
        ModLog.Verbose($"FrameWatch.Text: {text}");
        return text;
    }
}
