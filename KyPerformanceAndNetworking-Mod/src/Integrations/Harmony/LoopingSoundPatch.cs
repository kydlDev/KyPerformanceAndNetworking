// LoopingSoundPatch.cs - A fire that is lit again is one sound, not two (FIX-14).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A fire that is lit again is one sound, not two (FIX-14). The game adds it to its list at every start and takes
///     it off only when the fire is destroyed. The list is full after a few times, and other fires fall silent.
/// </summary>
[HarmonyPatch(typeof(AudioMan), "RegisterLoopingSound")]
internal static class LoopingSoundPatch
{
    internal static bool Prefix(ZSFX sfx, List<ZSFX> ___m_loopingSfx)
    {
        bool add = !___m_loopingSfx.Contains(sfx);
        FixesFeature.Sounds.Counter.Count(!add);
        if (RuleLog.Due("LoopingSoundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LoopingSoundPatch", RuleLog.DetailSeconds,
                $"LoopingSoundPatch: {___m_loopingSfx.Count} sound(s), returns {add}");
        }

        return add;
    }
}
