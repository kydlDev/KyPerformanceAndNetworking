// ServerSetsBytesPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server is about to change a value of a record (NET-23).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(byte[]))]
internal static class ServerSetsBytesPatch
{
    internal static void Prefix(ZDO __instance, int hash, byte[] bytes) =>
        ServerEdits.Look(__instance, RecordFields.Bytes, hash, bytes);
}
