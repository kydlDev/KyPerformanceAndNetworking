// FarPart.cs - One drawn part of an object that may be left out while it is too small in the picture (BIO-02, BIO-03).

using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     One drawn part of an object that may be left out while it is too small in the picture (BIO-02, BIO-03). Uses a
///     switch of the engine that the game only touches for the outer shell of places with their own weather, and those
///     are never a part here. So whatever the game or another mod shows and hides goes on beside it.
/// </summary>
internal sealed class FarPart
{
    // particles that have not appeared yet have no size
    private const float LeastParticles = 2f;
    private readonly Renderer _drawn;
    private readonly bool _glow;
    private readonly float _grain;
    private readonly ParticleSystem _particles;
    private float _size;
    private bool _still;
    private bool _wasPlaying;

    /// <param name="drawn">The part.</param>
    /// <param name="particles">Its particles, or null for a model.</param>
    /// <param name="grain">The size of one particle when it is only an extra of a fire, otherwise 0.</param>
    internal FarPart(Renderer drawn, ParticleSystem particles, float grain = 0f)
    {
        _grain = grain;
        _glow = particles != null && IsGlow(particles);
        _drawn = drawn;
        _particles = particles;
        _size = particles == null ? 0f : LeastParticles;
        Measure();
        if (RuleLog.Due("FarPart", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPart", RuleLog.DetailSeconds, $"FarPart: {drawn.name}, {_size:0.0}m, " +
                                                            $"particles={particles != null}");
        }
    }

    internal bool IsThere => _drawn != null;

    internal bool IsGone { get; private set; }

    /// <summary>One spot that stays for ever: the glow around a lamp or a fire.</summary>
    internal static bool IsGlow(ParticleSystem one)
    {
        ParticleSystem.MainModule main = one.main;
        bool result = main.maxParticles == 1 && float.IsPositiveInfinity(main.startLifetime.constant);
        return RuleLog.Decision("FarPart.IsGlow", result);
    }

    /// <summary>The largest size of one of its particles, in metres.</summary>
    internal static float Grain(ParticleSystem one)
    {
        return RuleLog.Decision("FarPart.Grain", one.main.startSize.constantMax * one.transform.lossyScale.y);
    }

    /// <summary>May it be left out now?</summary>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    /// <param name="limit">Parts of the picture smaller than this are left out.</param>
    internal bool MayGo(Vector3 eye, float tangent, float limit)
    {
        bool result = PictureShare.MayGo(IsGone, ShareAt(eye, tangent), limit) ||
                      FireExtras.MayRest(IsGone, _grain, Vector3.Distance(_drawn.bounds.center, eye), tangent);
        return RuleLog.Decision("FarPart.MayGo", result);
    }

    private bool Burns()
    {
        return RuleLog.Decision("FarPart.Burns", _particles.isPlaying && _particles.particleCount > 0);
    }

    /// <summary>
    ///     The glow is one spot that never moves or fades, so its particles need no work. It is drawn as before.
    /// </summary>
    /// <param name="stands">False: it goes on as the game made it.</param>
    internal void StandStill(bool stands)
    {
        bool can = _glow && IsThere && !IsGone;
        if (can && stands && Burns())
        {
            _particles.Pause(false);
            _still = true;
        }
        else if (can && !stands && _still)
        {
            _particles.Play(false);
            _still = false;
        }
        else
        {
            // nothing to do
        }

        if (RuleLog.Due("FarPart.StandStill", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPart.StandStill", RuleLog.DetailSeconds, $"FarPart.StandStill: glow={_glow}, " +
                                                                       $"stands={stands}, still={_still}");
        }
    }

    /// <summary>Its object is gone.</summary>
    internal void Leave()
    {
        HideBook.Lost(_drawn);
        if (RuleLog.Due("FarPart.Leave", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPart.Leave", RuleLog.DetailSeconds, $"FarPart.Leave: was left out={IsGone}");
        }
    }

    internal float ShareAt(Vector3 eye, float tangent)
    {
        if (!IsGone && _particles != null)
        {
            Measure();
        }

        float share = PictureShare.Of(_size, Vector3.Distance(_drawn.bounds.center, eye), tangent);
        if (RuleLog.Due("FarPart.ShareAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPart.ShareAt", RuleLog.DetailSeconds, $"FarPart.ShareAt: {_size:0.0}m, returns " +
                                                                    $"{share:0.0000}");
        }

        return share;
    }

    internal void Show(bool shows)
    {
        bool there = IsThere;
        if (there && shows == IsGone)
        {
            HideBook.Set(_drawn, HideBook.TooSmall, !shows);
            if (_particles != null)
            {
                Move(shows);
            }
        }

        IsGone = !shows && there;
        if (RuleLog.Due("FarPart.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPart.Show", RuleLog.DetailSeconds, $"FarPart.Show: there={there}, shows={shows}");
        }
    }

    // particles that nobody sees need not be moved either
    private void Move(bool moves)
    {
        if (moves && _wasPlaying)
        {
            _particles.Play(false);
        }

        if (!moves)
        {
            _wasPlaying = _particles.isPlaying || _still;
            _still = false;
            _particles.Pause(false);
        }

        if (RuleLog.Due("FarPart.Move", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPart.Move", RuleLog.DetailSeconds, $"FarPart.Move: moves={moves}, were " +
                                                                 $"moving={_wasPlaying}");
        }
    }

    private void Measure()
    {
        Vector3 size = _drawn.bounds.size;
        _size = Mathf.Max(_size, size.x, size.y, size.z);
        if (RuleLog.Due("FarPart.Measure", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPart.Measure", RuleLog.DetailSeconds, $"FarPart.Measure: {_size:0.0}m");
        }
    }
}
