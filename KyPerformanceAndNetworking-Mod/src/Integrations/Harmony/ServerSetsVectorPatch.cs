// ServerSetsVectorPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server is about to change a value of a record (NET-23).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(Vector3))]
internal static class ServerSetsVectorPatch
{
    internal static void Prefix(ZDO __instance, int hash, Vector3 value)
    {
        ServerEdits.Look(__instance, RecordFields.Vector, hash, value);

        if (RuleLog.Due("ServerSetsVectorPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerSetsVectorPatch.Prefix", RuleLog.DetailSeconds, $"ServerSetsVectorPatch.Prefix: " +
                $"{__instance.m_uid}, field={hash}, value={value}");
        }
    }
}
