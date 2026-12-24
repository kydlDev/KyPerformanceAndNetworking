// ServerSetsRotationPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server is about to change a value of a record (NET-23).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(Quaternion))]
internal static class ServerSetsRotationPatch
{
    internal static void Prefix(ZDO __instance, int hash, Quaternion value)
    {
        ServerEdits.Look(__instance, RecordFields.Rotation, hash, value);

        if (RuleLog.Due("ServerSetsRotationPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerSetsRotationPatch.Prefix", RuleLog.DetailSeconds, $"ServerSetsRotationPatch.Prefix: " +
                $"{__instance.m_uid}, field={hash}, value={value}");
        }
    }
}
