// TameOwnerPatch.cs - A tame that follows a player runs on that player's PC (OWN-08).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A tame that follows a player runs on that player's PC (OWN-08), so it keeps up with him. One that stays is not
///     moved, and none in the middle of a bite. Its new owner finds the player to follow in the record, like after a
///     login.
/// </summary>
// kydl:read-only-observer - it only says which PC runs the animal; the game moves it the same way there.
[HarmonyPatch(typeof(Tameable), "RPC_Command")]
internal static class TameOwnerPatch
{
    internal static void Postfix(MonsterAI ___m_monsterAI, ZNetView ___m_nview, Character ___m_character)
    {
        GameObject target = ___m_monsterAI != null ? ___m_monsterAI.GetFollowTarget() : null;
        Player leader = target != null ? target.GetComponent<Player>() : null;
        long to = leader != null ? leader.GetZDOID().UserID : 0L;
        bool gives = to != 0L && ___m_nview.IsOwner() && to != ZDOMan.GetSessionID() && !___m_character.InAttack();
        if (gives)
        {
            ___m_nview.GetZDO().SetOwner(to);
        }

        NetworkingFeature.Belongings.Counter.Count(gives);
        ModLog.Verbose($"TameOwnerPatch: follows {to}, given={gives}");
    }
}
