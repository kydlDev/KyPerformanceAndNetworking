// HouseRain.cs - Less rain and snow is made while the player is in a house (REN-27).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Less rain and snow is made while the player is in a house (REN-27): the game's own shelter decides, the same
///     that keeps him dry. Only the picture; what gets wet stays the same. Mist is left alone, because it hides
///     creatures.
/// </summary>
internal static class HouseRain
{
    private const float LookSeconds = 0.2f;

    private static readonly AccessTools.FieldRef<EnvMan, GameObject[]> Weather =
        AccessTools.FieldRefAccess<EnvMan, GameObject[]>("m_currentPSystems");

    private static readonly List<(ParticleSystem Part, float Usual)> Parts = new();
    private static GameObject[] _weather;
    private static float _lastLook;
    private static float _share = RainShare.All;

    internal static void Round(float now)
    {
        float passed = now - _lastLook;
        if (passed >= LookSeconds)
        {
            _lastLook = now;
            Look(Weather(EnvMan.instance), passed);
        }

        if (RuleLog.Due("HouseRain.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HouseRain.Round", RuleLog.DetailSeconds, $"HouseRain.Round: {Parts.Count} part(s), " +
                                                                    $"share={_share:0.00}");
        }
    }

    /// <summary>The weather is the game's again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"HouseRain.Forget: {Parts.Count} part(s), share was {_share:0.00}");
        Set(RainShare.All);
        Parts.Clear();
        _weather = null;
    }

    private static void Look(GameObject[] weather, float passed)
    {
        if (!ReferenceEquals(weather, _weather))
        {
            Forget();
            _weather = weather;
            Parts.AddRange((weather ?? new GameObject[0]).Where(IsNoMist)
                .SelectMany(one => one.GetComponentsInChildren<ParticleSystem>(true))
                .Select(part => (part, part.emission.rateOverTimeMultiplier)));
        }

        bool sheltered = Player.m_localPlayer != null && Player.m_localPlayer.InShelter();
        float share = RainShare.Next(_share, sheltered, DrawingSettings.HouseRainPercent.Value, passed);
        DrawingFeature.RainInHouses.Counter.Count(Parts.Count > 0 && share < RainShare.All);
        if (!Exactly.Same(share, _share))
        {
            Set(share);
        }

        if (RuleLog.Due("HouseRain.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HouseRain.Look", RuleLog.DetailSeconds, $"HouseRain.Look: sheltered={sheltered}, " +
                                                                   $"share={share:0.00}");
        }
    }

    private static void Set(float share)
    {
        _share = share;
        foreach ((ParticleSystem part, float usual) in Parts.Where(one => one.Part != null))
        {
            ParticleSystem.EmissionModule emission = part.emission;
            emission.rateOverTimeMultiplier = usual * share;
        }

        if (RuleLog.Due("HouseRain.Set", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HouseRain.Set", RuleLog.DetailSeconds, $"HouseRain.Set: {Parts.Count} part(s) make " +
                                                                  $"{share:0.00}");
        }
    }

    private static bool IsNoMist(GameObject one)
    {
        bool result = one != null && one.GetComponentInChildren<ParticleMist>(true) == null;
        return RuleLog.Decision("HouseRain.IsNoMist", result);
    }
}
