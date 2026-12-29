// CrowdedFire.cs - One fire, torch or lamp among many: its light, its glow, its flames and its shadows (REN-40).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     One fire, torch or lamp among many (REN-40): its light, its glow, its flames and its shadows. The wood stays,
///     and warmth, fuel, smoke and what the fire hurts are not touched.
/// </summary>
internal sealed class CrowdedFire
{
    // smaller changes nobody sees
    private const float Step = 0.01f;
    private readonly List<(ParticleSystem Fire, ParticleSystem.MinMaxGradient Colour, Renderer Drawn)> _flames;
    private readonly List<(ParticleSystem Flare, ParticleSystem.MinMaxGradient Colour)> _glows;
    private readonly List<FireLamp> _lamps;
    private readonly ZNetView _thing;
    private readonly List<(Renderer Part, ShadowCastingMode Mode)> _wood;
    private float _flame = 1f;
    private float _glow = 1f;
    private float _light = 1f;
    private bool _noWoodShadow;

    internal CrowdedFire(ZNetView thing)
    {
        _thing = thing;
        _lamps = thing.GetComponentsInChildren<Light>(true).Select(one => new FireLamp(one)).ToList();
        var fires = thing.GetComponentsInChildren<ParticleSystem>(true).Where(one => one.main.startColor.mode is
            ParticleSystemGradientMode.Color or ParticleSystemGradientMode.TwoColors).ToList();
        _glows = fires.Where(FarPart.IsGlow).Select(one => (one, one.main.startColor)).ToList();
        _flames = fires.Where(one => !FarPart.IsGlow(one))
            .Select(one => (one, one.main.startColor, one.GetComponent<Renderer>())).ToList();
        _wood = thing.GetComponentsInChildren<MeshRenderer>(true).Where(one => one.shadowCastingMode is
                ShadowCastingMode.On or ShadowCastingMode.TwoSided)
            .Select(one => ((Renderer)one, one.shadowCastingMode))
            .ToList();
        RuleLog.Verbose($"CrowdedFire: {thing.name}, {_lamps.Count} lamp(s), {_glows.Count} glow(s), {_flames.Count} " +
                        $"flame(s), {_wood.Count} part(s) of wood");
    }

    internal bool IsGone => _thing == null;

    /// <summary>Its place among all, 0 is the nearest.</summary>
    internal int Rank { get; set; }

    internal float Metres { get; private set; }

    /// <summary>When it had its last turn.</summary>
    internal float SeenAt { get; set; }

    /// <summary>What is left of its light, its glow and its flames now.</summary>
    internal (float Light, float Glow, float Flame) Now => (_light, _glow, _flame);

    internal bool IsLit()
    {
        bool lit = _thing != null &&
                   (_flames.Exists(one => one.Fire != null && one.Fire.gameObject.activeInHierarchy) ||
                    _glows.Exists(one => one.Flare != null &&
                                         one.Flare.gameObject.activeInHierarchy));
        return RuleLog.Decision("CrowdedFire.IsLit", lit);
    }

    internal void Measure(Vector3 eye)
    {
        Metres = _thing == null ? float.MaxValue : Vector3.Distance(_thing.transform.position, eye);
        if (RuleLog.Due("CrowdedFire.Measure", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFire.Measure", RuleLog.DetailSeconds, $"CrowdedFire.Measure: {Metres:0}m");
        }
    }

    /// <param name="fires">How many burn around the player.</param>
    /// <param name="seconds">Since its last turn.</param>
    internal void Look(int fires, float seconds)
    {
        float share = FireCrowd.Share(fires, Rank);
        float light = FireParts.Light ? share : 1f;
        float glow = FireParts.Glow ? share * FireCrowd.Glow(Metres, fires) : 1f;
        float flame = (FireParts.Flame ? FireCrowd.Flame(Metres, fires) : 1f) * (FireParts.FlameOfCrowd ? share : 1f);
        SetLamps(FireCrowd.Glide(_light, light, seconds), !FireParts.LampShadow || FireCrowd.HasShadows(share, Rank));
        SetGlows(FireCrowd.Glide(_glow, glow, seconds));
        SetFlames(FireCrowd.Glide(_flame, flame, seconds));
        SetWood(FireParts.WoodShadow && Metres > FireCrowd.WoodShadow);
        if (RuleLog.Due("CrowdedFire.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFire.Look", RuleLog.DetailSeconds, $"CrowdedFire.Look: rank {Rank} of {fires}, " +
                                                                     $"{Metres:0}m, {Now}");
        }
    }

    /// <summary>Everything as the game made it.</summary>
    internal void Restore()
    {
        if (_thing != null)
        {
            SetLamps(1f, true);
            SetGlows(1f);
            SetFlames(1f);
            SetWood(false);
        }
        else
        {
            _flames.ForEach(one => HideBook.Lost(one.Drawn));
        }

        if (RuleLog.Due("CrowdedFire.Restore", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFire.Restore", RuleLog.DetailSeconds, $"CrowdedFire.Restore: gone={IsGone}");
        }
    }

    private void SetLamps(float share, bool shadows)
    {
        _light = share;
        _lamps.ForEach(one => one.Set(share, shadows));
        if (RuleLog.Due("CrowdedFire.SetLamps", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFire.SetLamps", RuleLog.DetailSeconds, $"CrowdedFire.SetLamps: {share:0.00}");
        }
    }

    private void SetGlows(float share)
    {
        bool changes = Mathf.Abs(share - _glow) >= Step || (share is 0f or 1f && !Mathf.Approximately(share, _glow));
        if (changes)
        {
            _glow = share;
            _glows.Where(one => one.Flare != null).ToList()
                .ForEach(one => GlowingPlant.Shine(one.Flare, one.Colour, share));
        }

        if (RuleLog.Due("CrowdedFire.SetGlows", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFire.SetGlows", RuleLog.DetailSeconds, $"CrowdedFire.SetGlows: {share:0.00}, " +
                                                                         $"changes={changes}");
        }
    }

    // flames live for a second at most, so only new ones get the weaker colour
    private void SetFlames(float share)
    {
        bool changes = !Mathf.Approximately(share, _flame);
        if (changes)
        {
            _flame = share;
            foreach ((ParticleSystem fire, ParticleSystem.MinMaxGradient colour, Renderer drawn) in _flames.Where(one =>
                         one.Fire != null))
            {
                ParticleSystem.MainModule main = fire.main;
                main.startColor = GlowingPlant.Fainter(colour, share);
                HideBook.Set(drawn, HideBook.FarFire, share <= 0f);
            }
        }

        if (RuleLog.Due("CrowdedFire.SetFlames", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFire.SetFlames", RuleLog.DetailSeconds, $"CrowdedFire.SetFlames: {share:0.00}, " +
                                                                          $"changes={changes}");
        }
    }

    private void SetWood(bool noShadow)
    {
        bool changes = noShadow != _noWoodShadow;
        if (changes)
        {
            _noWoodShadow = noShadow;
            foreach ((Renderer part, ShadowCastingMode mode) in _wood.Where(one => one.Part != null))
            {
                part.shadowCastingMode = noShadow ? ShadowCastingMode.Off : mode;
            }
        }

        if (RuleLog.Due("CrowdedFire.SetWood", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFire.SetWood", RuleLog.DetailSeconds, $"CrowdedFire.SetWood: no shadow={noShadow}, " +
                                                                        $"changes={changes}");
        }
    }
}
