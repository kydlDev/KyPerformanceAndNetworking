// TameHomePatch.cs - A tame animal is at home where it is, so it does not give up a chase (OPT-03).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A tame animal is at home where it is, so it does not give up a chase (OPT-03).</summary>
// kydl:read-only-observer - the game calls it only on the PC that takes care of the animal; nothing is stored.
[HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
internal static class TameHomePatch
{
    internal static void Prefix(MonsterAI __instance, Character ___m_character, ref Vector3 ___m_spawnPoint)
    {
        bool tame = ___m_character.IsTamed() && ServerChoice.Allows;
        if (tame)
        {
            ___m_spawnPoint = __instance.transform.position;
        }

        GameplayFeature.Home.Counter.Count(tame);
        if (RuleLog.Due("TameHomePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TameHomePatch", RuleLog.DetailSeconds, $"TameHomePatch: {__instance.name}, tame={tame}");
        }
    }
}
