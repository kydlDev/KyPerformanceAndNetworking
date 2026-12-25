// EarlyFrame.cs - The next frame starts while the last picture is still being drawn (REN-13).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The next frame starts while the last picture is still being drawn (REN-13). The engine waits for that picture
///     before it does anything else. Creatures, physics and buildings do not need it, only the next picture does: so
///     the wait goes to the place just before that, and both kinds of work run side by side.
///     <see cref="EarlyStartTrial" /> looks whether it helps.
/// </summary>
internal static class EarlyFrame
{
    private const double MsPerSecond = 1000d;
    private static EarlyStartTrial _trial = new();
    private static bool _isEarly;
    private static bool _impossible;

    private static bool HasScreen { get; } = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

    internal static void Round(float now)
    {
        if (HasScreen && !_impossible)
        {
            Set(_trial.Frame(Time.unscaledDeltaTime * MsPerSecond, Time.realtimeSinceStartupAsDouble));
        }

        DrawingFeature.Early.Counter.Count(_isEarly);
        if (RuleLog.Due("EarlyFrame.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EarlyFrame.Round", RuleLog.DetailSeconds, $"EarlyFrame.Round: at {now:0}s, {Text()}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"EarlyFrame.Forget: {Text()}");
        Set(false);
        _trial = new EarlyStartTrial();
        _impossible = false;
    }

    internal static string Text()
    {
        string text = $"early={_isEarly}, usual {_trial.UsualMs:0.00} ms, early {_trial.EarlyMs:0.00} ms";
        return RuleLog.Decision("EarlyFrame.Text", text);
    }

    private static void Set(bool early)
    {
        bool changes = early != _isEarly;
        if (changes)
        {
            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
            bool moved = early
                ? Move(ref loop, typeof(TimeUpdate), typeof(PostLateUpdate),
                    typeof(PostLateUpdate.FinishFrameRendering))
                : Move(ref loop, typeof(PostLateUpdate), typeof(TimeUpdate), null);
            if (moved)
            {
                PlayerLoop.SetPlayerLoop(loop);
                _isEarly = early;
            }
            else
            {
                _impossible = true;
                ModLog.Info($"The next frame cannot start earlier: another mod has changed the order of the engine " +
                            $"({loop.subSystemList.Length} parts).");
            }
        }

        if (RuleLog.Due("EarlyFrame.Set", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EarlyFrame.Set", RuleLog.DetailSeconds, $"EarlyFrame.Set: early={early}, changes={changes}");
        }
    }

    // takes the wait out of one part of the frame and puts it into another, before a step or at the beginning
    private static bool Move(ref PlayerLoopSystem loop, Type from, Type to, Type before)
    {
        Type wait = typeof(TimeUpdate.WaitForLastPresentationAndUpdateTime);
        int source = Array.FindIndex(loop.subSystemList, part => part.type == from);
        int target = Array.FindIndex(loop.subSystemList, part => part.type == to);
        bool can = source >= 0 && target >= 0;
        if (can)
        {
            List<PlayerLoopSystem> old = Steps(loop.subSystemList[source]);
            List<PlayerLoopSystem> next = Steps(loop.subSystemList[target]);
            int at = old.FindIndex(step => step.type == wait);
            int place = before == null ? 0 : next.FindIndex(step => step.type == before);
            can = at >= 0 && place >= 0;
            if (can)
            {
                next.Insert(place, old[at]);
                old.RemoveAt(at);
                loop.subSystemList[source].subSystemList = old.ToArray();
                loop.subSystemList[target].subSystemList = next.ToArray();
            }
        }

        ModLog.Verbose($"EarlyFrame.Move: from {from.Name} to {to.Name}, returns {can}");
        return can;
    }

    private static List<PlayerLoopSystem> Steps(PlayerLoopSystem part)
    {
        List<PlayerLoopSystem> steps = part.subSystemList?.ToList() ?? new List<PlayerLoopSystem>();
        ModLog.Verbose($"EarlyFrame.Steps: {part.type.Name}, returns {steps.Count}");
        return steps;
    }
}
