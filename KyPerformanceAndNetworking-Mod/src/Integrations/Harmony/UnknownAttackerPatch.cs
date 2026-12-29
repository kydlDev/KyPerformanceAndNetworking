// UnknownAttackerPatch.cs - A hit counts also when the attacker is not there on this PC (OWN-06).

using System;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A hit counts also when the attacker is not there on this PC (OWN-06).</summary>
// kydl:read-only-observer - it only changes who is named in the hit; the game does the rest.
[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class UnknownAttackerPatch
{
    /// <summary>A blow is about to be judged, and it was judged.</summary>
    internal static Action<Character, HitData> Arrives { get; set; }

    internal static Action Judged { get; set; }

    internal static void Prefix(Character __instance, HitData hit)
    {
        Arrives?.Invoke(__instance, hit);
        bool missing = hit.HaveAttacker() && hit.GetAttacker() == null;
        if (missing)
        {
            ZDO attacker = ZDOMan.instance.GetZDO(hit.m_attacker);
            bool player = attacker != null &&
                          attacker.GetPrefab() == Game.instance.m_playerPrefab.name.GetStableHashCode();
            bool counts = HitRules.Counts(__instance.IsPlayer(), attacker != null, player);
            hit.m_attacker = counts ? ZDOID.None : hit.m_attacker;
            OwnerUnits.Hits.Counter.Count(counts);
        }

        if (RuleLog.Due("UnknownAttackerPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UnknownAttackerPatch", RuleLog.DetailSeconds,
                $"UnknownAttackerPatch: {__instance.name}, attacker missing={missing}");
        }
    }

    internal static void Finalizer(Character __instance)
    {
        Judged?.Invoke();
        if (RuleLog.Due("UnknownAttackerPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UnknownAttackerPatch.Finalizer", RuleLog.DetailSeconds,
                $"UnknownAttackerPatch.Finalizer: {__instance.name}");
        }
    }
}
