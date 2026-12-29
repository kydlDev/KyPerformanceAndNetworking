// LateBlockPatch.cs - How long was the shield up when the blow was dealt? (OWN-12)

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     How long was the shield up when the blow was dealt (OWN-12)? The game's own number comes back afterwards.
/// </summary>
// kydl:read-only-observer - the shield time is only another one while the blow is judged; no creature is moved.
[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
internal static class LateBlockPatch
{
    internal static void Prefix(ref float ___m_blockTimer, out float __state)
    {
        __state = ___m_blockTimer;
        ___m_blockTimer = LateHit.ShieldUp(___m_blockTimer, FairDefence.Delay);
        if (RuleLog.Due("LateBlockPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LateBlockPatch", RuleLog.DetailSeconds, $"LateBlockPatch: {__state:0.00}s counts as " +
                                                                   $"{___m_blockTimer:0.00}s");
        }
    }

    internal static void Finalizer(ref float ___m_blockTimer, float __state)
    {
        ___m_blockTimer = __state;
        if (RuleLog.Due("LateBlockPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LateBlockPatch.Finalizer", RuleLog.DetailSeconds, $"LateBlockPatch.Finalizer: " +
                                                                             $"{__state:0.00}s");
        }
    }
}
