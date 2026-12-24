// StandsPushPatch.cs - What stands on unchanged ground is not asked again whether it is buried (SIM-14).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Movement.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What stands on unchanged ground is not asked again whether it is buried (SIM-14).</summary>
[HarmonyPatch(typeof(StaticPhysics), "PushUp")]
internal static class StandsPushPatch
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
            ModLog.Warn($"StandsPushPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Standing, ex);
        }

        if (RuleLog.Due("StandsPushPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StandsPushPatch.Prefix", RuleLog.DetailSeconds, $"StandsPushPatch.Prefix: returns {run}");
        }

        return run;
    }

    internal static void Postfix(StaticPhysics __instance, bool __runOriginal)
    {
        try
        {
            if (__runOriginal)
            {
                StandingThings.Note(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"StandsPushPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Standing, ex);
        }

        if (RuleLog.Due("StandsPushPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StandsPushPatch.Postfix", RuleLog.DetailSeconds, $"StandsPushPatch.Postfix: " +
                $"checked={__runOriginal}");
        }
    }
}
