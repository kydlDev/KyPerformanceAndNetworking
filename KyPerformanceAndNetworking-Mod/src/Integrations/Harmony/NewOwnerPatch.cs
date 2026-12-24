// NewOwnerPatch.cs - Somebody else takes care of an object: the players near it are told at once (NET-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Somebody else takes care of an object: the players near it are told at once (NET-01).</summary>
[HarmonyPatch(typeof(ZDO), "SetOwnerInternal")]
internal static class NewOwnerPatch
{
    internal static void Prefix(ZDO __instance, long uid)
    {
        try
        {
            if (__instance.GetOwner() != uid)
            {
                SendTurns.OwnerChanged(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"NewOwnerPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Sending, ex);
        }

        if (RuleLog.Due("NewOwnerPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewOwnerPatch", RuleLog.DetailSeconds, $"NewOwnerPatch: owner={uid}");
        }
    }
}
