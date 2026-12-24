// PlayerLeftPatch.cs - Nobody notices a freeze when a player leaves (OWN-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Nobody notices a freeze when a player leaves (OWN-11).</summary>
[HarmonyPatch(typeof(ZDOMan), "RemoveOrphanNonPersistentZDOS")]
internal static class PlayerLeftPatch
{
    internal static bool Prefix(ZDOMan __instance)
    {
        bool run = true;
        try
        {
            // the slow search is part of the ownership pass; without that the game's own way stays
            if (LifecycleRules.IsAttached(NetworkingFeature.Ownership.State))
            {
                LeftBehind.Begin(__instance);
                run = false;
                if (CheckMode.On)
                {
                    LeftBehind.Check(__instance);
                }
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PlayerLeftPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Leaving, ex);
        }

        ModLog.Verbose($"PlayerLeftPatch: the game's method runs={run}");
        return run;
    }
}
