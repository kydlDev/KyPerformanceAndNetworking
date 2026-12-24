// OwnershipPassPatch.cs - The server looks who takes care of what, one player after the other (OWN-02).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server looks who takes care of what, one player after the other (OWN-02).</summary>
[HarmonyPatch(typeof(ZDOMan), "ReleaseZDOS")]
internal static class OwnershipPassPatch
{
    internal static bool Prefix(ZDOMan __instance, float dt)
    {
        bool run;
        try
        {
            OwnershipPass.Run(__instance, dt);
            run = !LifecycleRules.IsAttached(NetworkingFeature.Ownership.State);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"OwnershipPassPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Ownership, ex);
            run = !LifecycleRules.IsAttached(NetworkingFeature.Ownership.State);
        }

        if (RuleLog.Due("OwnershipPassPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipPassPatch", RuleLog.DetailSeconds, $"OwnershipPassPatch: the game's method " +
                                                                       $"runs={run}");
        }

        return run;
    }
}
