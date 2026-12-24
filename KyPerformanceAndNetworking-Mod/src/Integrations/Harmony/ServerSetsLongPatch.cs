// ServerSetsLongPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server is about to change a value of a record (NET-23).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(long))]
internal static class ServerSetsLongPatch
{
    internal static void Prefix(ZDO __instance, int hash, long value)
    {
        ServerEdits.Look(__instance, RecordFields.Long, hash, value);

        if (RuleLog.Due("ServerSetsLongPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerSetsLongPatch.Prefix", RuleLog.DetailSeconds, $"ServerSetsLongPatch.Prefix: " +
                                                                               $"{__instance.m_uid}, field={hash}, " +
                                                                               $"value={value}");
        }
    }
}
