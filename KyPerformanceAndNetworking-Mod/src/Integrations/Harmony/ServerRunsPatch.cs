// ServerRunsPatch.cs - A creature that the server runs is not given to a player as if nobody cared for it (OWN-14).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A creature that the server runs is not given to a player as if nobody cared for it (OWN-14).</summary>
[HarmonyPatch(typeof(ZDOMan), "IsInPeerActiveArea")]
internal static class ServerRunsPatch
{
    internal static void Postfix(Vector3 point, long uid, ref bool __result)
    {
        bool ours = !__result && uid == ZDOMan.GetSessionID() && ServerOwner.RunsAt(point);
        __result = RuleLog.Decision("ServerRunsPatch", __result || ours);
    }
}
