// ForcedRecordPatch.cs - What the game itself calls urgent does not wait for the player's next turn (NET-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What the game itself calls urgent does not wait for the player's next turn (NET-01).</summary>
[HarmonyPatch(typeof(ZDOMan.ZDOPeer), nameof(ZDOMan.ZDOPeer.ForceSendZDO))]
internal static class ForcedRecordPatch
{
    internal static void Postfix(ZDOMan.ZDOPeer __instance)
    {
        try
        {
            SendTurns.Hurry(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ForcedRecordPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Sending, ex);
        }

        if (RuleLog.Due("ForcedRecordPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ForcedRecordPatch", RuleLog.DetailSeconds, $"ForcedRecordPatch: for " +
                                                                      $"{__instance.m_peer?.m_playerName}");
        }
    }
}
