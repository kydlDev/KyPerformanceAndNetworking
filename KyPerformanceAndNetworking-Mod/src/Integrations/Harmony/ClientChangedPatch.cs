// ClientChangedPatch.cs - A record of a player's PC changed (NET-41).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A record of a player's PC changed (NET-41).</summary>
[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.ClientChanged))]
internal static class ClientChangedPatch
{
    internal static void Postfix(ZDOMan __instance, ZDOID id)
    {
        ClientList.Heard(__instance, id);
        if (RuleLog.Due("ClientChangedPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClientChangedPatch", RuleLog.DetailSeconds, $"ClientChangedPatch: {id}");
        }
    }
}
