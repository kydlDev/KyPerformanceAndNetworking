// StormHaze.cs - A storm draws fewer clouds of haze, each a little denser (REN-34).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     A storm draws fewer clouds of haze, each a little denser (REN-34). Only the picture: wind, cold and how far you
///     see through the fog stay as they are. Snowflakes, drops and the mist that hides creatures are left alone.
/// </summary>
internal static class StormHaze
{
    private const float LookSeconds = 0.5f;

    private static readonly AccessTools.FieldRef<EnvMan, GameObject[]> Weather =
        AccessTools.FieldRefAccess<EnvMan, GameObject[]>("m_currentPSystems");

    private static readonly List<(ParticleSystem Part, int Most, ParticleSystem.MinMaxGradient Color)> Parts = new();
    private static GameObject[] _weather;
    private static float _nextLook;
    private static int _percent = HazeRules.All;

    internal static void Round(float now)
    {
        if (now >= _nextLook && EnvMan.instance != null)
        {
            _nextLook = now + LookSeconds;
            Look(Weather(EnvMan.instance), DrawingSettings.StormHazePercent.Value);
        }

        if (RuleLog.Due("StormHaze.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StormHaze.Round", RuleLog.DetailSeconds,
                $"StormHaze.Round: {Parts.Count} layer(s), {_percent} %");
        }
    }

    /// <summary>The weather is the game's again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"StormHaze.Forget: {Parts.Count} layer(s), were at {_percent} %");
        Set(HazeRules.All);
        Parts.Clear();
        _weather = null;
        _nextLook = 0f;
    }

    private static void Look(GameObject[] weather, int percent)
    {
        if (!ReferenceEquals(weather, _weather))
        {
            Forget();
            _weather = weather;
            Parts.AddRange((weather ?? new GameObject[0])
                .Where(one => one != null && one.GetComponentInChildren<ParticleMist>(true) == null)
                .SelectMany(one => one.GetComponentsInChildren<ParticleSystem>(true))
                .Where(part => HazeRules.IsHaze(part.main.startSize.constantMax, part.main.maxParticles))
                .Select(part => (part, part.main.maxParticles, part.main.startColor)));
        }

        if (percent != _percent)
        {
            Set(percent);
        }

        DrawingFeature.ThinHaze.Counter.Count(Parts.Count > 0 && _percent < HazeRules.All);
        if (RuleLog.Due("StormHaze.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StormHaze.Look", RuleLog.DetailSeconds,
                $"StormHaze.Look: {percent} % of {Parts.Count} layer(s)");
        }
    }

    private static void Set(int percent)
    {
        _percent = percent;
        foreach ((ParticleSystem part, int most, ParticleSystem.MinMaxGradient color) in
                 Parts.Where(one => one.Part != null))
        {
            ParticleSystem.MainModule main = part.main;
            main.maxParticles = HazeRules.Count(most, percent);
            main.startColor = Denser(color, percent);
        }

        ModLog.Verbose($"StormHaze.Set: {Parts.Count} layer(s) at {percent} %");
    }

    // the kinds of colour that are made of one or two fixed ones; the others keep theirs
    private static ParticleSystem.MinMaxGradient Denser(ParticleSystem.MinMaxGradient usual, int percent)
    {
        ParticleSystem.MinMaxGradient result = usual;
        if (usual.mode == ParticleSystemGradientMode.Color)
        {
            result = new ParticleSystem.MinMaxGradient(Denser(usual.color, percent));
        }
        else if (usual.mode == ParticleSystemGradientMode.TwoColors)
        {
            result = new ParticleSystem.MinMaxGradient(Denser(usual.colorMin, percent),
                Denser(usual.colorMax, percent));
        }
        else
        {
            // a colour that changes over time stays as it is
        }

        ModLog.Verbose($"StormHaze.Denser: {usual.mode}, {percent} %");
        return result;
    }

    private static Color Denser(Color usual, int percent)
    {
        var dense = new Color(usual.r, usual.g, usual.b, HazeRules.Density(usual.a, percent));
        ModLog.Verbose($"StormHaze.Denser: {usual.a:0.00} -> {dense.a:0.00}");
        return dense;
    }
}
