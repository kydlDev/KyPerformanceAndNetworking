// LastDataPatch.cs - The connection is about to be closed: the last data goes first (NET-16).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The connection is about to be closed: the last data goes first (NET-16).</summary>
[HarmonyPatch(typeof(ZNet), "StopAll")]
internal static class LastDataPatch
{
    internal static void Prefix(ZNet __instance, bool suspending, bool ___m_haveStoped)
    {
        bool arrived = false;
        try
        {
            arrived = !suspending && !___m_haveStoped && LastData.Finish(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"LastDataPatch: the game closes the connection now - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Leave, ex);
        }

        NetworkingFeature.Leave.Counter.Count(arrived);
        ModLog.Verbose($"LastDataPatch: arrived={arrived}");
    }
}
