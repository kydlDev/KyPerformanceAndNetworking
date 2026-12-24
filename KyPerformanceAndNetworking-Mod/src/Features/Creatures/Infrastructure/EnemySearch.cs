// EnemySearch.cs - Finds a creature's target like the game, but looks at the nearest candidates first (SIM-09).

// kydl:read-only-observer - it reads creatures and answers which one is nearest; the game sets the target and moves
// them.

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>
///     Finds a creature's target like the game, but looks at the nearest candidates first (SIM-09). The game tests the
///     sight of every enemy, which asks physics, and then keeps the nearest one it can sense. The first one that is
///     sensed in order of distance is the same creature.
/// </summary>
internal static class EnemySearch
{
    // how far the game looks for a player when the creature hunts players, in metres
    private const float HuntDistance = 200f;

    private static readonly AccessTools.FieldRef<BaseAI, Character> Owner =
        AccessTools.FieldRefAccess<BaseAI, Character>("m_character");

    private static readonly NearestFirst<Character> Candidates = new();

    internal static Character Find(BaseAI creature)
    {
        Character self = Owner(creature);
        Vector3 place = creature.transform.position;
        Candidates.Clear();
        foreach (Character other in Character.GetAllCharacters())
        {
            if (IsCandidate(self, other))
            {
                Candidates.Add(other, Vector3.Distance(other.transform.position, place));
            }
        }

        int all = Candidates.Count;
        int tested = 0;
        Character found = null;
        for (Character next = Candidates.Take(); next != null && found == null; next = Candidates.Take())
        {
            tested++;
            found = creature.CanSenseTarget(next) ? next : null;
        }

        Candidates.Clear();
        CreaturesFeature.Search.Counter.Count(tested >= all);
        Character target = found == null && creature.HuntPlayer() ? HuntedPlayer(place) : found;
        if (RuleLog.Due("EnemySearch.Find", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EnemySearch.Find", RuleLog.DetailSeconds,
                $"EnemySearch.Find: {creature.name}, enemies={all}, tested={tested}, found={target != null}");
        }

        return target;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"EnemySearch.Forget: {Candidates.Count} candidate(s)");
        Candidates.Clear();
    }

    // the game's own conditions, in its order
    private static bool IsCandidate(Character self, Character other)
    {
        bool possible = BaseAI.IsEnemy(self, other) && !other.IsDead() && !other.m_aiSkipTarget &&
                        !(other == Player.m_localPlayer && CinematicsManager.IsPlaying());
        BaseAI mind = possible ? other.GetBaseAI() : null;
        bool candidate = possible && (mind == null || !mind.IsSleeping());
        if (RuleLog.Due("EnemySearch.IsCandidate", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EnemySearch.IsCandidate", RuleLog.DetailSeconds,
                $"EnemySearch.IsCandidate: enemy and alive={possible} -> {candidate}");
        }

        return candidate;
    }

    private static Character HuntedPlayer(Vector3 place)
    {
        Player player = Player.GetClosestPlayer(place, HuntDistance);
        bool hidden = player != null && (player.InDebugFlyMode() || player.InGhostMode());
        if (RuleLog.Due("EnemySearch.HuntedPlayer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EnemySearch.HuntedPlayer", RuleLog.DetailSeconds,
                $"EnemySearch.HuntedPlayer: found={player != null}, hidden={hidden}");
        }

        return hidden ? null : player;
    }
}
