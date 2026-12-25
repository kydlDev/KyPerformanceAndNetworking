// MistClockPatch.cs - The mist around you is made ten times a second at any frame rate (FIX-28).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The mist around you is made ten times a second at any frame rate (FIX-28).</summary>
[HarmonyPatch(typeof(ParticleMist), "Update")]
internal static class MistClockPatch
{
    // the game adds the length of a physics step in every frame, right after this
    internal static void Prefix(ParticleSystem ___m_ps, ref float ___m_accumulator)
    {
        float less = ___m_ps.emission.enabled ? MistPace.TooMuch(Time.fixedDeltaTime, Time.deltaTime) : 0f;
        ___m_accumulator -= less;
        DrawingFeature.Mist.Counter.Count(less > 0f);
        if (RuleLog.Due("MistClockPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistClockPatch", RuleLog.DetailSeconds, $"MistClockPatch: {less:0.000}s less");
        }
    }
}
