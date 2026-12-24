// ServerSetsFloatPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server is about to change a value of a record (NET-23).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(float))]
internal static class ServerSetsFloatPatch
{
    internal static void Prefix(ZDO __instance, int hash, float value)
    {
        ServerEdits.Look(__instance, RecordFields.Float, hash, value);

        if (RuleLog.Due("ServerSetsFloatPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerSetsFloatPatch.Prefix", RuleLog.DetailSeconds, $"ServerSetsFloatPatch.Prefix: " +
                $"{__instance.m_uid}, field={hash}, value={value}");
        }
    }
}
