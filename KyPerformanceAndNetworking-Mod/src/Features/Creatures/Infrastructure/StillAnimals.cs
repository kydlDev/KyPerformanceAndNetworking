// StillAnimals.cs - Animals of a herd that stand still are looked after in every fourth step (SIM-06). Off by default.

// kydl:read-only-observer - it leaves out steps of a body that does not move and adds the time to the next one.

using System.Runtime.CompilerServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>
///     Animals of a herd that stand still are looked after in every fourth step (SIM-06). In the game each of them asks
///     for ground, water, warmth and effects in all 50 steps of a second. Never: players, bosses, who swims, flies,
///     fights, is alerted, hunts, is ridden, pushed, burning, poisoned or on a ship.
/// </summary>
internal static class StillAnimals
{
    private const float CountSeconds = 1f;
    private static ConditionalWeakTable<Character, Rest> _rests = new();
    private static int _creatures;
    private static float _nextCount;
    private static int _step;
    private static float _stepAt;

    /// <summary>
    ///     Expected outcome: false only when this step can be left out; then its time is added to a later one.
    /// </summary>
    internal static bool Runs(Character creature, bool moves, Vector3 push, SEMan effects, ref float seconds)
    {
        Count();
        Rest rest = _rests.GetOrCreateValue(creature);
        bool calm = !moves && push == Vector3.zero && IsCalm(creature) && effects.GetStatusEffects().Count == 0;
        rest.StillFor = calm ? rest.StillFor + seconds : 0f;
        bool rests = calm && RestRules.MayRest(_creatures, rest.StillFor,
            Player.IsPlayerInRange(creature.transform.position, RestRules.AwakeMetres));
        bool runs = !rests || RestRules.IsTurn(_step, creature.GetInstanceID());
        if (runs)
        {
            seconds += rest.Owed;
            rest.Owed = 0f;
        }
        else
        {
            rest.Owed += seconds;
        }

        RestFeature.Still.Counter.Count(runs);
        if (RuleLog.Due("StillAnimals.Runs", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StillAnimals.Runs", RuleLog.DetailSeconds, $"StillAnimals.Runs: {creature.name}, " +
                                                                      $"calm={calm}, still for {rest.StillFor:0.0}s, " +
                                                                      $"returns {runs}");
        }

        return runs;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"StillAnimals.Forget: {_creatures} creature(s)");
        _rests = new ConditionalWeakTable<Character, Rest>();
        _creatures = 0;
        _nextCount = 0f;
    }

    // the cheap questions first
    private static bool IsCalm(Character creature)
    {
        BaseAI mind = creature.GetBaseAI();
        bool ours = mind != null && !IsLeftAlone(creature) && creature.IsOwner() && !creature.IsBoss();
        bool calm = ours && !mind.IsAlerted() && !mind.HaveTarget();
        return RuleLog.Decision("StillAnimals.IsCalm", calm && Stands(creature) && IsFree(creature));
    }

    private static bool Stands(Character creature)
    {
        bool stands = creature.IsOnGround() && !creature.IsFlying() && !creature.IsSwimming();
        return RuleLog.Decision("StillAnimals.Stands", stands && creature.GetStandingOnShip() == null);
    }

    private static bool IsFree(Character creature)
    {
        bool fights = creature.IsDead() || creature.InAttack() || creature.IsStaggering();
        return RuleLog.Decision("StillAnimals.IsFree", !fights && !creature.IsAttached() && !creature.HaveRider());
    }

    private static bool IsLeftAlone(Character creature)
    {
        bool alone = LeftAlone.Count > 0 && LeftAlone.Has(Utils.GetPrefabName(creature.gameObject).GetStableHashCode());
        return RuleLog.Decision("StillAnimals.IsLeftAlone", alone);
    }

    // once per physics step, however many creatures ask
    private static void Count()
    {
        if (!Mathf.Approximately(_stepAt, Time.fixedTime))
        {
            _stepAt = Time.fixedTime;
            _step++;
        }

        if (Time.fixedTime >= _nextCount || Time.fixedTime < _nextCount - CountSeconds)
        {
            _nextCount = Time.fixedTime + CountSeconds;
            _creatures = Character.GetAllCharacters().Count;
        }

        if (RuleLog.Due("StillAnimals.Count", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StillAnimals.Count", RuleLog.DetailSeconds, $"StillAnimals.Count: {_creatures}, step " +
                                                                       $"{_step}");
        }
    }

    private sealed class Rest
    {
        /// <summary>Seconds without any movement.</summary>
        internal float StillFor { get; set; }

        /// <summary>Seconds that were left out and are still to be added.</summary>
        internal float Owed { get; set; }
    }
}
