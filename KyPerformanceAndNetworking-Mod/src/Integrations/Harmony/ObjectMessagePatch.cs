// ObjectMessagePatch.cs - Very many actions on objects in one moment are done over several frames (EXT-02).
// kydl:read-only-observer - creatures and players are only asked for, to let their messages through at once

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.MassActions.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Very many actions on objects in one moment are done over several frames (EXT-02).</summary>
[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.HandleRoutedRPC))]
internal static class ObjectMessagePatch
{
    internal static bool Prefix(ZNetView __instance, ZRoutedRpc.RoutedRPCData rpcData, out bool __state)
    {
        bool run = true;
        __state = false;
        try
        {
            run = MassActions.Arrives(__instance, rpcData);
            __state = run && MassActions.Begin(rpcData);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"ObjectMessagePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MassActionsFeature.Turns, ex);
        }

        if (RuleLog.Due("ObjectMessagePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectMessagePatch", RuleLog.DetailSeconds, $"ObjectMessagePatch: returns {run}");
        }

        return run;
    }

    // also after an error in the game's method or in another mod
    internal static void Finalizer(bool __state)
    {
        if (__state)
        {
            MassActions.End();
        }

        if (RuleLog.Due("ObjectMessagePatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectMessagePatch.Finalizer", RuleLog.DetailSeconds, $"ObjectMessagePatch.Finalizer: " +
                $"counted={__state}");
        }
    }
}
