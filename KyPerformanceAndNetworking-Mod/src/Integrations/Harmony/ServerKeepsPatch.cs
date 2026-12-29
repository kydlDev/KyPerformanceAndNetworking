// ServerKeepsPatch.cs - A creature that the server runs is not taken by the PC of a player (OWN-17).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A creature that the server runs is not taken by the PC of a player (OWN-17).</summary>
[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.ClaimOwnership))]
internal static class ServerKeepsPatch
{
    internal static bool Prefix(ZNetView __instance)
    {
        bool takes = !ServerWord.Keeps(__instance.GetZDO());
        return RuleLog.Decision("ServerKeepsPatch", takes);
    }
}
