// FarFlame.cs - One flame or glow of a fire that may show the picture of another one while it is far away (REN-14).

using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     One flame or glow of a fire that may show the picture of another one while it is far away (REN-14). It uses the
///     switch of the drawn part itself; the one of the far particles (BIO-03) stays free for those.
/// </summary>
internal sealed class FarFlame
{
    private const float Straight = 0.999f, SameSize = 0.02f;
    private readonly ParticleSystemRenderer _drawn;
    private readonly ParticleSystemCullingMode _usual;
    private bool _wasPlaying;

    internal FarFlame(ParticleSystem particles)
    {
        Particles = particles;
        _drawn = particles.GetComponent<ParticleSystemRenderer>();
        _usual = particles.main.cullingMode;
        At = particles.transform.position;
        Turn = particles.transform.rotation;
        if (RuleLog.Due("FarFlame", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarFlame", RuleLog.DetailSeconds, $"FarFlame: {particles.name} at {At}");
        }
    }

    internal ParticleSystem Particles { get; }

    internal Vector3 At { get; }

    internal Quaternion Turn { get; }

    /// <summary>Does it show the picture of another one now?</summary>
    internal bool Shares { get; private set; }

    /// <summary>Its size in the world, the same in all directions.</summary>
    internal float Size => Particles.transform.localScale.x;

    /// <summary>Does it burn, and is it not left out as a small spot?</summary>
    internal bool Burns => Particles != null && Particles.gameObject.activeInHierarchy && !_drawn.forceRenderingOff;

    /// <summary>
    ///     Can its picture be shown at another place at all? Only plain spots that face the eye, without a light, a
    ///     trail or further particles, on a piece that stands upright.
    /// </summary>
    internal static bool CanShare(ParticleSystem one, Transform piece)
    {
        Vector3 scale = one.transform.localScale;
        bool straight = Vector3.Dot(piece.up, Vector3.up) > Straight && Mathf.Abs(scale.x - scale.y) < SameSize &&
                        Mathf.Abs(scale.x - scale.z) < SameSize;
        bool result = straight && IsPlain(one) && one.TryGetComponent(out ParticleSystemRenderer drawn) &&
                      FacesTheEye(drawn);
        return RuleLog.Decision("FarFlame.CanShare", result);
    }

    private static bool IsPlain(ParticleSystem one)
    {
        bool plain = one.main.loop && !one.trails.enabled && !one.lights.enabled && !one.subEmitters.enabled;
        plain = plain && !one.collision.enabled && !one.trigger.enabled;
        return RuleLog.Decision("FarFlame.IsPlain", plain);
    }

    private static bool FacesTheEye(ParticleSystemRenderer drawn)
    {
        bool faces = drawn.renderMode is ParticleSystemRenderMode.Billboard
            or ParticleSystemRenderMode.VerticalBillboard;
        faces = faces && drawn.enabled && drawn.alignment == ParticleSystemRenderSpace.View &&
                drawn.sharedMaterial != null;
        return RuleLog.Decision("FarFlame.FacesTheEye", faces);
    }

    /// <summary>Is it far enough away and burning, so it takes part?</summary>
    internal bool TakesPart(Vector3 eye)
    {
        bool result = Burns && FlameShare.IsFar(Shares, Vector3.Distance(eye, At));
        return RuleLog.Decision("FarFlame.TakesPart", result);
    }

    /// <summary>It is one of those whose picture the others show: it has to run even when nobody looks at it.</summary>
    internal void Lead(bool leads)
    {
        if (Particles != null)
        {
            ParticleSystem.MainModule main = Particles.main;
            ParticleSystemCullingMode wanted = leads ? ParticleSystemCullingMode.AlwaysSimulate : _usual;
            if (main.cullingMode != wanted)
            {
                main.cullingMode = wanted;
            }
        }

        if (RuleLog.Due("FarFlame.Lead", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarFlame.Lead", RuleLog.DetailSeconds, $"FarFlame.Lead: at {At}, leads={leads}");
        }
    }

    /// <summary>It rests and shows the picture of another one, or runs by itself again.</summary>
    internal void Share(bool shares)
    {
        bool changes = Particles != null && shares != Shares;
        if (changes && shares)
        {
            _wasPlaying = Particles.isPlaying;
            Particles.Pause(false);
            _drawn.enabled = false;
        }
        else if (changes)
        {
            _drawn.enabled = true;
            if (_wasPlaying)
            {
                Particles.Play(false);
            }
        }
        else
        {
            // it stays as it is
        }

        Shares = shares;
        if (RuleLog.Due("FarFlame.Share", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarFlame.Share", RuleLog.DetailSeconds, $"FarFlame.Share: at {At}, changes={changes}, " +
                                                                   $"shares={shares}");
        }
    }
}
