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
    private readonly ParticleSystem _particles;
    private float _size;
    private bool _wasPlaying;

    /// <param name="drawn">The part.</param>
    /// <param name="particles">Its particles, or null for a model.</param>
    internal FarPart(Renderer drawn, ParticleSystem particles)
    {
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
            _drawn.forceRenderingOff = !shows;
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
            _wasPlaying = _particles.isPlaying;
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
