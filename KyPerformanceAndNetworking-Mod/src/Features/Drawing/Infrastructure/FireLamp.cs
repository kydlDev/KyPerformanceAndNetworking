// FireLamp.cs - The lamp of one fire: how bright it is and whether it throws shadows (REN-40).

using HarmonyLib;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The lamp of one fire (REN-40): how bright it is and whether it throws shadows. The game sets the brightness in
///     every frame from a usual value and switches shadows by distance, so those two are changed, and flickering and
///     fading go on as in the game.
/// </summary>
internal sealed class FireLamp
{
    private static readonly AccessTools.FieldRef<LightFlicker, float> Usual =
        AccessTools.FieldRefAccess<LightFlicker, float>("m_baseIntensity");

    private readonly LightFlicker _flicker;
    private readonly Light _light;
    private readonly LightLod _lod;
    private float _bright;
    private bool _known;
    private float _shadowReach;

    internal FireLamp(Light light)
    {
        _light = light;
        _flicker = light.GetComponent<LightFlicker>();
        _lod = light.GetComponent<LightLod>();
        RuleLog.Verbose($"FireLamp: {light.name}, flickers={_flicker != null}, by distance={_lod != null}");
    }

    // the game reads its own values when the lamp is lit for the first time
    private void Learn()
    {
        if (!_known)
        {
            _known = true;
            _bright = _flicker == null ? _light.intensity : Usual(_flicker);
            _shadowReach = _lod == null ? 0f : _lod.m_shadowDistance;
        }

        RuleLog.Decision("FireLamp.Learn", _bright);
    }

    private void Shine(float bright, float shadowReach)
    {
        if (_flicker != null)
        {
            Usual(_flicker) = bright;
        }
        else
        {
            _light.intensity = bright;
        }

        if (_lod != null)
        {
            _lod.m_shadowDistance = shadowReach;
        }

        RuleLog.Decision("FireLamp.Shine", bright);
    }

    internal void Set(float share, bool shadows)
    {
        // not lit yet, or gone
        bool there = _light != null && (_known || _light.gameObject.activeInHierarchy);
        if (there)
        {
            Learn();
            Shine(_bright * share, shadows ? _shadowReach : 0f);
        }

        if (RuleLog.Due("FireLamp.Set", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FireLamp.Set", RuleLog.DetailSeconds, $"FireLamp.Set: there={there}, {share:0.00} of " +
                                                                 $"{_bright:0.00}, shadows={shadows}");
        }
    }
}
