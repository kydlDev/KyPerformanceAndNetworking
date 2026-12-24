// SendWindowPatch.cs - A connection with a larger window reports the backlog the game's own window would leave
// (NET-03).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A connection with a larger window reports the backlog the game's own window would leave (NET-03). The game's
///     fixed limit then lets more through by itself, and nobody else sees a queue that never gets empty. Crossplay
///     connections are another class and stay as they are.
/// </summary>
[HarmonyPatch(typeof(ZSteamSocket), nameof(ZSteamSocket.GetSendQueueSize))]
internal static class SendWindowPatch
{
    internal static void Postfix(ZSteamSocket __instance, ref int __result)
    {
        int real = __result;
        try
        {
            __result = SendWindow.Reported(__instance, real);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SendWindowPatch: reports the real {real} bytes - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Window, ex);
        }

        if (RuleLog.Due("SendWindowPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendWindowPatch", RuleLog.DetailSeconds, $"SendWindowPatch: real={real}B -> {__result}B");
        }
    }
}
