// SendListPatch.cs - The game collects the records for one player (NET-06).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The game collects the records for one player (NET-06).</summary>
[HarmonyPatch(typeof(ZDOMan), "CreateSyncList")]
internal static class SendListPatch
{
    internal static void Prefix(ZDOMan.ZDOPeer peer) => SendList.Begin(peer);

    // also after an error in the game's method
    internal static void Finalizer() => SendList.End();
}
