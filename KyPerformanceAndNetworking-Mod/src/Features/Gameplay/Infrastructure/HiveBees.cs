// HiveBees.cs - Only a few bees fly around a beehive (OPT-08).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>Only a few bees fly around a beehive (OPT-08). The honey stays the same.</summary>
internal static class HiveBees
{
    private static readonly ParticleShare Particles = new(Fewer.BeeShare);

    /// <summary>Every beehive that is there already, when the setting is switched on in a world.</summary>
    internal static void ThinAll()
    {
        Restore();
        Beehive[] hives = Object.FindObjectsByType<Beehive>(FindObjectsSortMode.None);
        foreach (Beehive hive in hives)
        {
            Thin(hive);
        }

        ModLog.Verbose($"HiveBees.ThinAll: {hives.Length} beehive(s)");
    }

    internal static void Thin(Beehive hive)
    {
        int effects = hive.m_beeEffect == null ? 0 : Particles.Thin(hive.m_beeEffect);
        GameplayFeature.Bees.Counter.Count(effects > 0);
        ModLog.Verbose($"HiveBees.Thin: {hive.name}, {effects} effect(s)");
    }

    internal static void Restore()
    {
        ModLog.Verbose($"HiveBees.Restore: {Particles.Changed} effect(s) get their bees back");
        Particles.Restore();
    }
}
