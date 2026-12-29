// QualitySteps.cs - What the governor may take away from the far picture, and how it comes back (FND-10).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     What the governor may take away from the far picture, and how it comes back (FND-10). Never anything near you,
///     never how far the world lives, never a rule of the game. The game's own settings are only changed in memory.
/// </summary>
internal static class QualitySteps
{
    private const double MsPerSecond = 1000d;

    private static readonly Step[] Steps =
    {
        new("shadows of small things from 35 m", () => SmallShadows.Reach, value => SmallShadows.Reach = value,
            before => Math.Min(before, 35f)),
        new("four lights with shadows", () => LightLod.m_shadowLimit, value => LightLod.m_shadowLimit = (int)value,
            before => before < 0f ? 4f : Math.Min(before, 4f)),
        new("twenty lights", () => LightLod.m_lightLimit, value => LightLod.m_lightLimit = (int)value,
            before => before < 0f ? 20f : Math.Min(before, 20f)),
        new("shadows a third less far", () => QualitySettings.shadowDistance,
            value => QualitySettings.shadowDistance = value, before => before * 0.67f),
        new("grass a quarter less far", () => ClutterSystem.instance.m_distance,
            value => ClutterSystem.instance.m_distance = value, before => before * 0.75f),
        new("simpler models a fifth nearer", () => QualitySettings.lodBias, value => QualitySettings.lodBias = value,
            before => before * 0.8f)
    };

    private static readonly Governor Judge = new(Steps.Length);
    private static readonly List<int> Done = new();
    private static float _nextSecond;
    private static int _frames;

    /// <summary>How many steps are taken now.</summary>
    internal static int Taken => Done.Count;

    internal static void Round(float now)
    {
        _frames++;
        // a dedicated server draws nothing, so there is nothing to take away
        bool draws = ClutterSystem.instance != null && (ZNet.instance == null || !ZNet.instance.IsDedicated());
        if (now >= _nextSecond && draws && !SpareTime.Loading)
        {
            double frameMs = MsPerSecond / Math.Max(1, _frames) * Math.Max(1f, now - _nextSecond + 1f);
            _nextSecond = now + 1f;
            _frames = 0;
            int wanted = DrawingSettings.KeepFrameRate.Value;
            if (Judge.Second(now, frameMs, MsPerSecond / Math.Max(1, wanted), FrameWatch.AtCap(frameMs)))
            {
                Apply();
            }
        }

        if (RuleLog.Due("QualitySteps.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QualitySteps.Round", RuleLog.DetailSeconds, $"QualitySteps.Round: {Done.Count} step(s) " +
                                                                       $"taken");
        }
    }

    internal static string Text()
    {
        string text = Done.Count == 0 ? "nothing taken away" : string.Join(", ", Done.Select(step => Steps[step].Name));
        ModLog.Verbose($"QualitySteps.Text: {text}");
        return text;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"QualitySteps.Forget: {Done.Count} step(s) go back");
        Judge.Clear();
        Apply();
        _nextSecond = 0f;
    }

    private static void Apply()
    {
        foreach (int step in Done.Except(Judge.Taken).ToList())
        {
            Steps[step].Back();
            Done.Remove(step);
        }

        foreach (int step in Judge.Taken.Except(Done).ToList())
        {
            Steps[step].Take();
            Done.Add(step);
        }

        ModLog.Info($"Keeping the frame rate: {Text()}.");
    }

    private sealed class Step
    {
        private readonly Func<float, float> _less;
        private readonly Func<float> _read;
        private readonly Action<float> _write;
        private float _after;
        private float _before;

        internal Step(string name, Func<float> read, Action<float> write, Func<float, float> less)
        {
            Name = name;
            _read = read;
            _write = write;
            _less = less;
            ModLog.Verbose($"QualitySteps.Step: {name}");
        }

        internal string Name { get; }

        internal void Take()
        {
            _before = _read();
            _after = _less(_before);
            _write(_after);
            ModLog.Verbose($"QualitySteps.Take: {Name}, {_before} -> {_after}");
        }

        // when the player changed the game's settings in between, his value stays; the grass goes with its world
        internal void Back()
        {
            bool ours = (Name.StartsWith("grass") && ClutterSystem.instance == null) || Exactly.Same(_read(), _after);
            if (ours && (ClutterSystem.instance != null || !Name.StartsWith("grass")))
            {
                _write(_before);
            }

            ModLog.Verbose($"QualitySteps.Back: {Name}, ours={ours}, {_before}");
        }
    }
}
