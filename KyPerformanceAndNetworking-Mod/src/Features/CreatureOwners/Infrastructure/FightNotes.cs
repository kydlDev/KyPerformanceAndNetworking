// FightNotes.cs - What a creature knows about its fight goes along to its new owner (OWN-05).

// kydl:read-only-observer - it hands the values of a fight from one PC to the other; the game moves the creature.

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>
///     What a creature knows about its fight goes along to its new owner (OWN-05): whom it hunts, where it saw him
///     last, how close it is to staggering, and what pushes it. None of that is in its record, so in the game it
///     forgets.
/// </summary>
internal static class FightNotes
{
    private const float MostAway = 200f;
    private const float MostPush = 100f;
    private const float MostSeconds = 120f;

    private static readonly AccessTools.FieldRef<MonsterAI, Character> Target =
        AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

    private static readonly AccessTools.FieldRef<MonsterAI, Vector3> LastSeen =
        AccessTools.FieldRefAccess<MonsterAI, Vector3>("m_lastKnownTargetPos");

    private static readonly AccessTools.FieldRef<MonsterAI, float> SinceAttack =
        AccessTools.FieldRefAccess<MonsterAI, float>("m_timeSinceAttacking");

    private static readonly AccessTools.FieldRef<MonsterAI, float> SinceSensed =
        AccessTools.FieldRefAccess<MonsterAI, float>("m_timeSinceSensedTargetCreature");

    private static readonly AccessTools.FieldRef<Character, float> Stagger =
        AccessTools.FieldRefAccess<Character, float>("m_staggerDamage");

    private static readonly AccessTools.FieldRef<Character, Vector3> Push =
        AccessTools.FieldRefAccess<Character, Vector3>("m_pushForce");

    /// <summary>Whom does it hunt? Expected outcome: null for nobody.</summary>
    internal static Character TargetOf(Character creature)
    {
        Character target = creature.GetBaseAI() is MonsterAI mind ? Target(mind) : null;
        if (RuleLog.Due("FightNotes.TargetOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FightNotes.TargetOf", RuleLog.DetailSeconds, $"FightNotes.TargetOf: {creature.name}, " +
                $"hunts={target != null}");
        }

        return target;
    }

    internal static ZPackage Write(Character creature)
    {
        var notes = new ZPackage();
        var mind = creature.GetBaseAI() as MonsterAI;
        Character target = mind == null ? null : Target(mind);
        notes.Write(target == null ? ZDOID.None : target.GetZDOID());
        notes.Write(mind == null ? Vector3.zero : LastSeen(mind));
        notes.Write(mind == null ? 0f : SinceAttack(mind));
        notes.Write(mind == null ? 0f : SinceSensed(mind));
        notes.Write(Stagger(creature));
        notes.Write(Push(creature));
        ModLog.Verbose($"FightNotes.Write: {creature.name}, hunts={target != null}, {notes.Size()} bytes");
        return notes;
    }

    /// <summary>Every value is checked: it comes from another PC.</summary>
    internal static void Read(ZPackage notes, Character creature)
    {
        ZDOID hunted = notes.ReadZDOID();
        Vector3 seen = notes.ReadVector3();
        float sinceAttack = notes.ReadSingle();
        float sinceSensed = notes.ReadSingle();
        float stagger = notes.ReadSingle();
        Vector3 push = notes.ReadVector3();
        GameObject target = ZNetScene.instance.FindInstance(hunted);
        bool sound = Vector3.Distance(seen, creature.transform.position) < MostAway && stagger >= 0f &&
                     stagger < creature.GetMaxHealth() && push.magnitude < MostPush;
        if (sound && target != null && creature.GetBaseAI() is MonsterAI mind)
        {
            Target(mind) = target.GetComponent<Character>();
            LastSeen(mind) = seen;
            SinceAttack(mind) = Mathf.Clamp(sinceAttack, 0f, MostSeconds);
            SinceSensed(mind) = Mathf.Clamp(sinceSensed, 0f, MostSeconds);
        }

        if (sound)
        {
            Stagger(creature) = stagger;
            Push(creature) = push;
        }

        ModLog.Verbose($"FightNotes.Read: {creature.name}, sound={sound}, hunts={target != null}");
    }
}
