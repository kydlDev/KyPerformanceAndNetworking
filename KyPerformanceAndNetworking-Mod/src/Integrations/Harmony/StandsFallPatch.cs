// StandsFallPatch.cs - What stands on unchanged ground is not asked again whether it falls (SIM-14).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Movement.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What stands on unchanged ground is not asked again whether it falls (SIM-14).</summary>
[HarmonyPatch(typeof(StaticPhysics), "CheckFall")]
internal static class StandsFallPatch
{
    internal static bool Prefix(StaticPhysics __instance)
    {
        bool run = true;
        try
        {
            run = !StandingThings.Stands(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"StandsFallPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Standing, ex);
        }

        if (RuleLog.Due("StandsFallPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StandsFallPatch.Prefix", RuleLog.DetailSeconds, $"StandsFallPatch.Prefix: returns {run}");
        }

        return run;
    }

    internal static void Postfix(StaticPhysics __instance, bool __runOriginal)
    {
        try
        {
            if (__runOriginal && !__instance.m_pushUp)
            {
                StandingThings.Note(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"StandsFallPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Standing, ex);
        }

        if (RuleLog.Due("StandsFallPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StandsFallPatch.Postfix", RuleLog.DetailSeconds, $"StandsFallPatch.Postfix: " +
                $"checked={__runOriginal}");
        }
    }
}
