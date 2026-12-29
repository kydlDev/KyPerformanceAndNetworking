// QuietMovers.cs - Floating items and creatures that only tremble are told to the others less often (NET-07).

// kydl:read-only-observer - it decides when the game's own method may store a position; it moves nothing.

using System.Runtime.CompilerServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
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
        bool own = wasOwner && view.IsValid() && view.IsOwner();
        if (own && body == null)
        {
            tells = TellsBird(_movers.GetValue(thing, Make), thing.transform.position);
        }
        else if (own)
        {
            Mover mover = _movers.GetValue(thing, Make);
            tells = TellsBody(mover, body) && !(mover.Kind == Kind.Creature && WaitsUnseen(thing.gameObject));
            if (tells)
            {
                mover.Told(body);
            }

            RecordUnits.Movers.Counter.Count(tells);
        }
        else
        {
            // somebody else moves it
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

    /// <summary>
    ///     Does nobody else see this creature, and is it not its turn (MOT-09)? In the game a PC tells the server about
    ///     its creatures twenty times a second, also when no other player is anywhere near them.
    /// </summary>
    internal static bool WaitsUnseen(GameObject creature)
    {
        bool waits = LifecycleRules.IsAttached(RecordUnits.Unseen.State) &&
                     ToNearestOther(creature.transform.position) >= QuietRules.UnseenMetres &&
                     !QuietRules.IsTurn(Time.timeAsDouble, Time.deltaTime, creature.GetInstanceID());
        RecordUnits.Unseen.Counter.Count(!waits);
        return RuleLog.Decision("QuietMovers.WaitsUnseen", waits);
    }

    // a bird has no body, so its speed is not known to the others
    private static bool TellsBird(Mover mover, Vector3 place)
    {
        bool tells = true;
        if (mover.Kind == Kind.Bird && LifecycleRules.IsAttached(RecordUnits.FarAnimals.State))
        {
            tells = QuietRules.TellsBird(Time.timeAsDouble - mover.At, ToNearestOther(place));
            mover.At = tells ? Time.timeAsDouble : mover.At;
            RecordUnits.FarAnimals.Counter.Count(tells);
        }

        return RuleLog.Decision("QuietMovers.TellsBird", tells);
    }

    private static bool TellsBody(Mover mover, Rigidbody body)
    {
        bool tells = mover.Kind switch
        {
            Kind.Loose => QuietRules.TellsLoose(Time.timeAsDouble - mover.At,
                Vector3.Distance(body.position, mover.Place), (body.linearVelocity - mover.Speed).magnitude),
            Kind.Fish => TellsFish(mover, body),
            Kind.Creature => QuietRules.TellsCreature(IsBusy(mover.Character),
                Vector3.Distance(body.position, mover.Place), Quaternion.Angle(body.rotation, mover.Turn),
                body.linearVelocity.magnitude, mover.Speed.magnitude),
            _ => mover.Kind == Kind.Other
        };
        return RuleLog.Decision("QuietMovers.TellsBody", tells);
    }

    private static bool TellsFish(Mover mover, Rigidbody body)
    {
        double seconds = Time.timeAsDouble - mover.At;
        float moved = Vector3.Distance(body.position, mover.Place);
        float faster = (body.linearVelocity - mover.Speed).magnitude;
        bool tells = QuietRules.TellsLoose(seconds, moved, faster);
        if (tells && LifecycleRules.IsAttached(RecordUnits.FarAnimals.State))
        {
            tells = QuietRules.TellsFish(seconds, moved, faster, ToNearestOther(body.position));
            RecordUnits.FarAnimals.Counter.Count(tells);
        }

        return RuleLog.Decision("QuietMovers.TellsFish", tells);
    }

    // who sees it on another PC; nobody there is endlessly far
    private static float ToNearestOther(Vector3 place)
    {
        float nearest = float.MaxValue;
        foreach (Player player in Player.GetAllPlayers())
        {
            if (player != Player.m_localPlayer)
            {
                nearest = Mathf.Min(nearest, Vector3.Distance(player.transform.position, place));
            }
        }

        if (RuleLog.Due("QuietMovers.ToNearestOther", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QuietMovers.ToNearestOther", RuleLog.DetailSeconds,
                $"QuietMovers.ToNearestOther: returns {nearest:0}m");
        }

        return nearest;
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
        else if (!carries && thing.GetComponent<Fish>() != null)
        {
            kind = Kind.Fish;
        }
        else if (!carries && thing.GetComponent<ItemDrop>() != null)
        {
            kind = Kind.Loose;
        }
        else if (!carries && thing.GetComponent<RandomFlyingBird>() != null)
        {
            kind = Kind.Bird;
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
        Fish,
        Bird,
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
