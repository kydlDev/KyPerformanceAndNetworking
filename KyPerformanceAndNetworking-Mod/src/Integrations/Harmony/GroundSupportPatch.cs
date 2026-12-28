// GroundSupportPatch.cs - A piece whose ground and neighbours did not change keeps its support without a new check
// (SIM-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A piece whose ground and neighbours did not change keeps its support without a new check (SIM-01).
/// </summary>
[HarmonyPatch(typeof(WearNTear), "UpdateSupport")]
internal static class GroundSupportPatch
{
    private static readonly Func<WearNTear, float> MaxSupport =
        AccessTools.MethodDelegate<Func<WearNTear, float>>(AccessTools.Method(typeof(WearNTear), "GetMaxSupport"));

    internal static bool Prefix(WearNTear __instance, float ___m_support, bool ___m_clearCachedSupport,
        out float? __state)
    {
        bool run;
        __state = null;
        try
        {
            // a piece that was just placed must tell its neighbours, which only the game's method does
            run = ___m_clearCachedSupport || !(GroundSupport.Holds(__instance, ___m_support) ||
                                               NeighbourSupport.Holds(__instance, ___m_support,
                                                   GroundSupport.RevisionAt(__instance.transform.position)));
            BuildingsFeature.Support.Counter.Count(run);
            if (!run && CheckMode.On)
            {
                __state = ___m_support;
                run = CheckMode.GameRunsToo(BuildingsFeature.Support);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GroundSupportPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(BuildingsFeature.Support, ex);
            run = !LifecycleRules.IsAttached(BuildingsFeature.Support.State);
        }

        if (RuleLog.Due("GroundSupportPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSupportPatch", RuleLog.DetailSeconds, $"GroundSupportPatch: the game's method " +
                                                                       $"runs={run}");
        }

        return run;
    }

    internal static void Postfix(WearNTear __instance, float ___m_support, bool __runOriginal, float? __state)
    {
        try
        {
            if (__state.HasValue && CheckMode.CanCompare(BuildingsFeature.Support, __runOriginal))
            {
                BuildingsFeature.Support.Compare(Exactly.Same(___m_support, __state.Value),
                    $"{__instance.name}, ours={__state.Value:R}, game={___m_support:R}");
            }

            bool onGround = __runOriginal && Exactly.Same(___m_support, MaxSupport(__instance)) &&
                            GroundSupport.Remember(__instance, ___m_support);
            if (__runOriginal && !onGround && !__state.HasValue)
            {
                NeighbourSupport.Remember(__instance, ___m_support,
                    GroundSupport.RevisionAt(__instance.transform.position));
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GroundSupportPatch.Postfix: nothing remembered - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(BuildingsFeature.Support, ex);
        }

        if (RuleLog.Due("GroundSupportPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSupportPatch.Postfix", RuleLog.DetailSeconds,
                $"GroundSupportPatch.Postfix: checked by the game={__runOriginal}, support={___m_support:0.0}");
        }
    }
}
