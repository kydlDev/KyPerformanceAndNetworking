// HeatTestHooks.cs - the DrakesTestLab hooks for the heat haze of the Ashlands (REN-41).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the heat haze of the Ashlands: each part of it alone, on and off (REN-41).
/// </summary>
internal static class HeatTestHooks
{
    private const float Percent = 100f;

    private static readonly AccessTools.FieldRef<Character, float> Level =
        AccessTools.FieldRefAccess<Character, float>("m_lavaHeatLevel");

    private static readonly AccessTools.FieldRef<Character, Dictionary<ParticleSystem, float>> Around =
        AccessTools.FieldRefAccess<Character, Dictionary<ParticleSystem, float>>("m_lavaHeatParticles");

    private static HeatDistortImageEffect _shimmer;
    private static HeatDistortImageEffect _nobody;
    private static float _cooling;

    /// The player is so hot from now on, in percent, and does not cool down; 0 ends it. Stay below 70: from there on it
    /// hurts.
    [TestHook("KyPerformanceAndNetworking.heatHold")]
    internal static int HeatHold(int percent)
    {
        Character player = Player.m_localPlayer;
        if (player.m_heatCooldownBase > 0f)
        {
            _cooling = player.m_heatCooldownBase;
        }

        player.m_heatCooldownBase = percent > 0 ? 0f : _cooling;
        Level(player) = percent / Percent;
        ModLog.Info($"HeatTestHooks.HeatHold: {percent} %, cools {player.m_heatCooldownBase}");
        return percent;
    }

    /// The shimmer of the whole picture, "on" or "off". Returns whether it is drawn.
    [TestHook("KyPerformanceAndNetworking.heatShimmer")]
    private static bool HeatShimmer(string state)
    {
        GameCamera camera = GameCamera.instance;
        if (_shimmer == null)
        {
            _shimmer = camera.m_heatDistortImageEffect;
            var place = new GameObject("KyPAN nobody's shimmer");
            place.SetActive(false);
            _nobody = place.AddComponent<HeatDistortImageEffect>();
        }

        // the game switches the one it knows on and off in every step
        bool on = state == "on";
        camera.m_heatDistortImageEffect = on ? _shimmer : _nobody;
        _shimmer.enabled = on;
        ModLog.Info($"HeatTestHooks.HeatShimmer: {state}, intensity {_shimmer.m_intensity:0.00}");
        return _shimmer.isActiveAndEnabled;
    }

    /// The particles around a hot player, "on" or "off". Returns how many are in the air.
    [TestHook("KyPerformanceAndNetworking.heatParticles")]
    private static int HeatParticles(string state)
    {
        ParticleSystem[] systems = Around(Player.m_localPlayer).Keys.Where(one => one != null).ToArray();
        systems.Do(one => one.gameObject.SetActive(state == "on"));
        int count = systems.Sum(one => one.particleCount);
        ModLog.Info($"HeatTestHooks.HeatParticles: {state}, {systems.Length} system(s), {count} particle(s)");
        return count;
    }

    /// The layers of the weather that is on now (ash, cinders, smoke), "on" or "off". Returns how many layers.
    [TestHook("KyPerformanceAndNetworking.weatherDrawn")]
    private static int WeatherDrawn(string state)
    {
        List<Renderer> layers = BasePartsTestHooks.Weather();
        layers.ForEach(one => one.forceRenderingOff = state != "on");
        ModLog.Info($"HeatTestHooks.WeatherDrawn: {state}, {layers.Count} layer(s)");
        return layers.Count;
    }
}
