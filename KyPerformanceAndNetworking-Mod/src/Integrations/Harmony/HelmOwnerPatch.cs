// HelmOwnerPatch.cs - Who takes the helm runs the ship (OWN-08).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Who takes the helm runs the ship (OWN-08), so it answers him without a delay. The game leaves it with whoever
///     had it, as long as he is on board. Runs on the PC that had it until now.
/// </summary>
[HarmonyPatch(typeof(ShipControlls), "RPC_RequestControl")]
internal static class HelmOwnerPatch
{
    internal static void Postfix(ShipControlls __instance, long sender, long playerID, ZNetView ___m_nview)
    {
        bool gives = ___m_nview.IsOwner() && sender != ZDOMan.GetSessionID() && __instance.GetUser() == playerID;
        if (gives)
        {
            ___m_nview.GetZDO().SetOwner(sender);
        }

        NetworkingFeature.Belongings.Counter.Count(gives);
        ModLog.Verbose($"HelmOwnerPatch: to {sender}={gives}");
    }
}
