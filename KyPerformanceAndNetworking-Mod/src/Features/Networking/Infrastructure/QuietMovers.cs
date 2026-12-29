// QuietMovers.cs - Floating items and creatures that only tremble are told to the others less often (NET-07).

// kydl:read-only-observer - it decides when the game's own method may store a position; it moves nothing.

using System.Runtime.CompilerServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Floating items and creatures that only tremble are told to the others less often (NET-07). Never held back:
///     players, ships, carts, projectiles, chests, and everything that fights or is ridden.
/// </summary>
internal static class QuietMovers
{
    private static ConditionalWeakTable<ZSyncTransform, Mover> _movers = new();

    /// <summary>May the game store where the thing is now? Expected outcome: true whenever it is not sure.</summary>
    internal static bool Tells(ZSyncTransform thing, ZNetView view, Rigidbody body, bool wasOwner)
    {
        bool tells = true;
        if (wasOwner && body != null && view.IsValid() && view.IsOwner())
        {
            Mover mover = _movers.GetValue(thing, Make);
            tells = mover.Kind switch
            {
                Kind.Loose => QuietRules.TellsLoose(Time.timeAsDouble - mover.At,
                    Vector3.Distance(body.position, mover.Place), (body.linearVelocity - mover.Speed).magnitude),
                Kind.Creature => QuietRules.TellsCreature(IsBusy(mover.Character),
                    Vector3.Distance(body.position, mover.Place), Quaternion.Angle(body.rotation, mover.Turn),
                    body.linearVelocity.magnitude, mover.Speed.magnitude),
                _ => mover.Kind == Kind.Other
            };
            if (tells)
            {
                mover.Told(body);
            }

            NetworkingFeature.Movers.Counter.Count(tells);
        }

        if (RuleLog.Due("QuietMovers.Tells", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QuietMovers.Tells", RuleLog.DetailSeconds, $"QuietMovers.Tells: {thing.name}, returns " +
                                                                      $"{tells}");
        }

        return tells;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"QuietMovers.Forget: tells loose things every {QuietRules.LooseSeconds:0.0}s");
        _movers = new ConditionalWeakTable<ZSyncTransform, Mover>();
    }

    private static bool IsBusy(Character creature)
    {
        BaseAI mind = creature.GetBaseAI();
        bool busy = mind == null || mind.IsAlerted() || mind.HaveTarget() || creature.InAttack();
        busy = busy || creature.IsStaggering() || creature.GetStandingOnShip() != null;
        if (RuleLog.Due("QuietMovers.IsBusy", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QuietMovers.IsBusy", RuleLog.DetailSeconds, $"QuietMovers.IsBusy: {creature.name}, " +
                                                                       $"returns {busy}");
        }

        return busy;
    }

    private static bool Carries(ZSyncTransform thing)
    {
        bool carries = thing.GetComponent<Container>() != null || thing.GetComponent<Ship>() != null ||
                       thing.GetComponent<Vagon>() != null || thing.GetComponent<Projectile>() != null;
        return RuleLog.Decision("QuietMovers.Carries",
            carries || thing.GetComponentInChildren<Sadle>(true) != null);
    }

    private static Mover Make(ZSyncTransform thing)
    {
        Character creature = thing.GetComponent<Character>();
        bool carries = Carries(thing);
        Kind kind = Kind.Other;
        if (!carries && creature != null && !creature.IsPlayer())
        {
            kind = Kind.Creature;
        }
        else if (!carries && (thing.GetComponent<ItemDrop>() != null || thing.GetComponent<Fish>() != null))
        {
            kind = Kind.Loose;
        }
        else
        {
            // told as often as the game wants
        }

        ModLog.Verbose($"QuietMovers.Make: {thing.name} is {kind}");
        return new Mover { Kind = kind, Character = creature, At = double.NegativeInfinity, Speed = Vector3.one };
    }

    private enum Kind
    {
        Other,
        Loose,
        Creature
    }

    private sealed class Mover
    {
        internal Kind Kind { get; set; }

        internal Character Character { get; set; }

        /// <summary>When, where and how fast it was, as the others know it.</summary>
        internal double At { get; set; }

        internal Vector3 Place { get; private set; }

        internal Quaternion Turn { get; private set; }

        internal Vector3 Speed { get; set; }

        internal void Told(Rigidbody body)
        {
            At = Time.timeAsDouble;
            Place = body.position;
            Turn = body.rotation;
            Speed = body.linearVelocity;
            if (RuleLog.Due("QuietMovers.Told", RuleLog.DetailSeconds))
            {
                RuleLog.Every("QuietMovers.Told", RuleLog.DetailSeconds, $"QuietMovers.Told: at {Place}");
            }
        }
    }
}
