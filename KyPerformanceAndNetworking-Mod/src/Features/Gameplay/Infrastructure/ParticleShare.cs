// ParticleShare.cs - Lets particle effects make fewer particles, and gives them back their own numbers (OPT-06, 08).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>Lets particle effects make fewer particles, and gives them back their own numbers (OPT-06, 08).</summary>
internal sealed class ParticleShare
{
    private const int LookForGoneAt = 256;

    private readonly List<(ParticleSystem System, float Rate, float DistanceRate, int Most,
        ParticleSystem.Burst[] Bursts)> _changed = new();

    private readonly float _share;
    private int _lookForGoneAt = LookForGoneAt;

    /// <param name="share">The share of the particles that stays.</param>
    internal ParticleShare(float share)
    {
        _share = share;
        ModLog.Verbose($"ParticleShare: keeps {share:0.00}");
    }

    /// <summary>How many effects make fewer particles now.</summary>
    internal int Changed => _changed.Count;

    /// <summary>Expected outcome: how many effects now make fewer particles.</summary>
    internal int Thin(GameObject thing)
    {
        ParticleSystem[] systems = thing.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem system in systems)
        {
            Thin(system);
        }

        if (_changed.Count >= _lookForGoneAt)
        {
            _changed.RemoveAll(original => original.System == null);
            _lookForGoneAt = Mathf.Max(LookForGoneAt, _changed.Count * Units.Twice);
        }

        ModLog.Verbose($"ParticleShare.Thin: {thing.name}, returns {systems.Length}");
        return systems.Length;
    }

    internal void Restore()
    {
        ModLog.Verbose($"ParticleShare.Restore: {_changed.Count} effect(s)");
        foreach ((ParticleSystem System, float Rate, float DistanceRate, int Most, ParticleSystem.Burst[] Bursts)
                 original in _changed)
        {
            if (original.System != null)
            {
                ParticleSystem.EmissionModule emission = original.System.emission;
                ParticleSystem.MainModule main = original.System.main;
                emission.rateOverTimeMultiplier = original.Rate;
                emission.rateOverDistanceMultiplier = original.DistanceRate;
                emission.SetBursts(original.Bursts);
                main.maxParticles = original.Most;
            }
        }

        _changed.Clear();
        _lookForGoneAt = LookForGoneAt;
    }

    private void Thin(ParticleSystem system)
    {
        ParticleSystem.EmissionModule emission = system.emission;
        ParticleSystem.MainModule main = system.main;
        var bursts = new ParticleSystem.Burst[emission.burstCount];
        emission.GetBursts(bursts);
        _changed.Add((system, emission.rateOverTimeMultiplier, emission.rateOverDistanceMultiplier,
            main.maxParticles, (ParticleSystem.Burst[])bursts.Clone()));
        emission.rateOverTimeMultiplier *= _share;
        emission.rateOverDistanceMultiplier *= _share;
        main.maxParticles = Mathf.CeilToInt(Fewer.Count(main.maxParticles, _share));
        for (int i = 0; i < bursts.Length; i++)
        {
            ParticleSystem.MinMaxCurve count = bursts[i].count;
            count.constantMin = Fewer.Count(count.constantMin, _share);
            count.constantMax = Fewer.Count(count.constantMax, _share);
            count.curveMultiplier = Fewer.Count(count.curveMultiplier, _share);
            bursts[i].count = count;
        }

        emission.SetBursts(bursts);
        ModLog.Verbose($"ParticleShare.Thin: {system.name}, bursts={bursts.Length}, most={main.maxParticles}");
    }
}
