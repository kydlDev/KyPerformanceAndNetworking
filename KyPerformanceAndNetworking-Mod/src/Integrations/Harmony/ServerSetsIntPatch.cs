// ServerSetsIntPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server is about to change a value of a record (NET-23).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(int), typeof(bool))]
internal static class ServerSetsIntPatch
{
    internal static void Prefix(ZDO __instance, int hash, int value)
    {
        ServerEdits.Look(__instance, RecordFields.Int, hash, value);

        if (RuleLog.Due("ServerSetsIntPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerSetsIntPatch.Prefix", RuleLog.DetailSeconds, $"ServerSetsIntPatch.Prefix: " +
                                                                              $"{__instance.m_uid}, field={hash}, " +
                                                                              $"value={value}");
        }
    }
}
