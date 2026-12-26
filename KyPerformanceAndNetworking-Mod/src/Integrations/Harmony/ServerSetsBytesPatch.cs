// ServerSetsBytesPatch.cs - The server is about to change a value of a record (NET-23).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The server is about to change a value of a record (NET-23). A block of bytes that says the same as before is not
///     sent and saved again (NET-32): of two blocks the game only compares whether they are the same one in memory.
/// </summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Set), typeof(int), typeof(byte[]))]
internal static class ServerSetsBytesPatch
{
    internal static bool Prefix(ZDO __instance, int hash, byte[] bytes)
    {
        bool same = LifecycleRules.IsAttached(NetworkingFeature.Blocks.State) &&
                    SameBytes.Are(__instance.GetByteArray(hash), bytes);
        NetworkingFeature.Blocks.Counter.Count(!same);
        ServerEdits.Look(__instance, RecordFields.Bytes, hash, bytes);

        if (RuleLog.Due("ServerSetsBytesPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ServerSetsBytesPatch.Prefix", RuleLog.DetailSeconds, $"ServerSetsBytesPatch.Prefix: " +
                $"{__instance.m_uid}, field={hash}, {bytes?.Length} bytes, same={same}");
        }

        return !same;
    }
}
