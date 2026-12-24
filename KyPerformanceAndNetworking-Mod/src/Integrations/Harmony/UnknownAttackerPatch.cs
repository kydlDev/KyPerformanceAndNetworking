// UnknownAttackerPatch.cs - A hit counts also when the attacker is not there on this PC (OWN-06).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A hit counts also when the attacker is not there on this PC (OWN-06).</summary>
// kydl:read-only-observer - it only changes who is named in the hit; the game does the rest.
[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class UnknownAttackerPatch
{
    internal static void Prefix(Character __instance, HitData hit)
    {
        bool missing = hit.HaveAttacker() && hit.GetAttacker() == null;
        if (missing)
        {
            ZDO attacker = ZDOMan.instance.GetZDO(hit.m_attacker);
            bool player = attacker != null &&
                          attacker.GetPrefab() == Game.instance.m_playerPrefab.name.GetStableHashCode();
            bool counts = HitRules.Counts(__instance.IsPlayer(), attacker != null, player);
            hit.m_attacker = counts ? ZDOID.None : hit.m_attacker;
            NetworkingFeature.Hits.Counter.Count(counts);
        }

        if (RuleLog.Due("UnknownAttackerPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UnknownAttackerPatch", RuleLog.DetailSeconds,
                $"UnknownAttackerPatch: {__instance.name}, attacker missing={missing}");
        }
    }
}
