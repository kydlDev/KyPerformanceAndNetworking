// ServerSetsTextPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server is about to change a value of a record (NET-23).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(string))]
internal static class ServerSetsTextPatch
{
    internal static void Prefix(ZDO __instance, int hash, string value)
    {
        ServerEdits.Look(__instance, RecordFields.Text, hash, value);

        if (RuleLog.Due("ServerSetsTextPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerSetsTextPatch.Prefix", RuleLog.DetailSeconds, $"ServerSetsTextPatch.Prefix: " +
                                                                               $"{__instance.m_uid}, field={hash}, " +
                                                                               $"{value?.Length} characters");
        }
    }
}
