// GlowingPlant.cs - One glowing plant: its light, its flare and its shining model, each as bright as wanted (REN-08).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     One glowing plant (REN-08): its light, its flare and its shining model, each as bright as wanted. Plants of a
///     kind share one dimmed material, so the engine draws them together as before.
/// </summary>
internal sealed class GlowingPlant
{
    // the small sparks around a plant are no glow
    private const float LeastFlare = 0.5f;

    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    private static readonly Dictionary<Material, Material> Dimmed = new();
    private static ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[1];

    private readonly List<(ParticleSystem Flare, ParticleSystem.MinMaxGradient Colour)> _flares;
    private readonly List<(Light Light, float Bright)> _lights;
    private readonly List<(MeshRenderer Model, Material[] Looks)> _models;
    private readonly float _share;
    private bool _isOff;

    /// <param name="thing">The plant.</param>
    /// <param name="lights">Its lights.</param>
    /// <param name="share">How much of its glow stays, 0 to 1.</param>
    internal GlowingPlant(Component thing, IEnumerable<Light> lights, float share)
    {
        _share = share;
        _lights = lights.Select(light => (light, light.intensity)).ToList();
        _flares = thing.GetComponentsInChildren<ParticleSystem>(true)
            .Where(one => one.main.startSize.constantMax >= LeastFlare && one.main.startColor.mode is
                ParticleSystemGradientMode.Color or ParticleSystemGradientMode.TwoColors)
            .Select(one => (one, one.main.startColor)).ToList();
        _models = thing.GetComponentsInChildren<MeshRenderer>(true).Where(one => one.sharedMaterials.Any(Shines))
            .Select(one => (one, one.sharedMaterials)).ToList();
        _flares.ForEach(one => Shine(one.Flare, one.Colour, share));
        _models.ForEach(one => one.Model.sharedMaterials = one.Looks.Select(look => Dim(look, share)).ToArray());
        RuleLog.Verbose($"GlowingPlant: {thing.name}, {_lights.Count} light(s), {_flares.Count} flare(s), " +
                        $"{_models.Count} model(s), {share:0.00} of the glow");
    }

    internal bool IsGone => _lights.TrueForAll(one => one.Light == null);

    /// <summary>How many of its lights are off because it is far away.</summary>
    internal int Resting => _isOff ? _lights.Count : 0;

    /// <summary>The light on the ground, which nobody sees from afar.</summary>
    internal void Look(Vector3 eye)
    {
        foreach ((Light light, float bright) in _lights.Where(one => one.Light != null))
        {
            float share = PlantLightReach.Share(Vector3.Distance(light.transform.position, eye));
            if (share <= 0f)
            {
                _isOff |= light.enabled;
                light.enabled = false;
            }
            else
            {
                // only what was switched off here comes back
                light.enabled |= _isOff;
                _isOff = false;
                light.intensity = bright * share * _share;
            }
        }

        if (RuleLog.Due("GlowingPlant.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GlowingPlant.Look", RuleLog.DetailSeconds, $"GlowingPlant.Look: off={_isOff}");
        }
    }

    /// <summary>Everything as the game made it.</summary>
    internal void Restore()
    {
        foreach ((Light light, float bright) in _lights.Where(one => one.Light != null))
        {
            light.enabled |= _isOff;
            light.intensity = bright;
        }

        _isOff = false;
        _flares.Where(one => one.Flare != null).ToList().ForEach(one => Shine(one.Flare, one.Colour, 1f));
        _models.Where(one => one.Model != null).ToList().ForEach(one => one.Model.sharedMaterials = one.Looks);
        if (RuleLog.Due("GlowingPlant.Restore", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GlowingPlant.Restore", RuleLog.DetailSeconds, $"GlowingPlant.Restore: {_lights.Count} " +
                                                                         $"light(s)");
        }
    }

    /// <summary>No plant uses the dimmed materials any more.</summary>
    internal static void ForgetLooks()
    {
        RuleLog.Verbose($"GlowingPlant.ForgetLooks: {Dimmed.Count} material(s)");
        foreach (Material look in Dimmed.Values)
        {
            Object.Destroy(look);
        }

        Dimmed.Clear();
    }

    private static bool Shines(Material look)
    {
        bool result = look != null && look.HasProperty(Emission) && look.GetColor(Emission).maxColorComponent > 0f;
        return RuleLog.Decision("GlowingPlant.Shines", result);
    }

    private static Material Dim(Material look, float share)
    {
        Material result = look;
        if (Shines(look) && !Dimmed.TryGetValue(look, out result))
        {
            Dimmed[look] = result = new Material(look);
            result.SetColor(Emission, look.GetColor(Emission) * share);
        }

        return RuleLog.Decision("GlowingPlant.Dim", result);
    }

    /// <summary>The same colours with less alpha; only for one or two colours.</summary>
    internal static ParticleSystem.MinMaxGradient Fainter(ParticleSystem.MinMaxGradient own, float share)
    {
        ParticleSystem.MinMaxGradient result = own.mode == ParticleSystemGradientMode.TwoColors
            ? new ParticleSystem.MinMaxGradient(Fainter(own.colorMin, share), Fainter(own.colorMax, share))
            : Fainter(own.color, share);
        return RuleLog.Decision("GlowingPlant.Fainter", result);
    }

    private static Color Fainter(Color colour, float share)
    {
        colour.a *= share;
        return RuleLog.Decision("GlowingPlant.Fainter", colour);
    }

    /// <summary>The flare is one spot that stays for ever, so the one that is there changes too.</summary>
    internal static void Shine(ParticleSystem flare, ParticleSystem.MinMaxGradient own, float share)
    {
        bool two = own.mode == ParticleSystemGradientMode.TwoColors;
        Color least = Fainter(two ? own.colorMin : own.color, share), most = Fainter(own.colorMax, share);
        Color colour = two ? Color.Lerp(least, most, 0.5f) : least;
        ParticleSystem.MainModule main = flare.main;
        main.startColor = two ? new ParticleSystem.MinMaxGradient(least, most) : colour;
        if (_particles.Length < flare.particleCount)
        {
            _particles = new ParticleSystem.Particle[flare.particleCount];
        }

        int count = flare.GetParticles(_particles);
        for (int i = 0; i < count; i++)
        {
            _particles[i].startColor = colour;
        }

        flare.SetParticles(_particles, count);
        if (RuleLog.Due("GlowingPlant.Shine", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GlowingPlant.Shine", RuleLog.DetailSeconds, $"GlowingPlant.Shine: {count} spot(s), alpha " +
                                                                       $"{colour.a:0.000}");
        }
    }
}
