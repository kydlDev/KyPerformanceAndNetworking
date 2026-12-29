// FootContacts.cs - Finds what a creature stands on without making a new list for every touch (HRD-01).

// kydl:read-only-observer - it notes the same ground the game would note; the game moves the creature.

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>
///     Finds what a creature stands on without making a new list for every touch (HRD-01). The game asks for that list
///     for every pair of bodies that touch, in every physics step. In a tight herd these are thousands a second, and
///     every list is garbage at once. Here one list is used again and again; the rules are the game's own.
/// </summary>
internal static class FootContacts
{
    private const float NoStandUp = -100f;
    private const float StandUpTime = 2f;
    private const float JustJumped = 0.1f;
    private const float SteepestGround = 0.1f;

    private static readonly AccessTools.FieldRef<Character, bool> Touches = Field<bool>("m_groundContact");
    private static readonly AccessTools.FieldRef<Character, Vector3> Normal = Field<Vector3>("m_groundContactNormal");
    private static readonly AccessTools.FieldRef<Character, Vector3> Point = Field<Vector3>("m_groundContactPoint");

    private static readonly AccessTools.FieldRef<Character, Collider> Lowest =
        Field<Collider>("m_lowestContactCollider");

    private static readonly AccessTools.FieldRef<Character, float> StandUp = Field<float>("m_standUp");
    private static readonly AccessTools.FieldRef<Character, float> JumpTimer = Field<float>("m_jumpTimer");
    private static readonly AccessTools.FieldRef<Character, float> HitWorld = Field<float>("m_hitWorldTime");

    private static readonly AccessTools.FieldRef<Character, CapsuleCollider> Body =
        Field<CapsuleCollider>("m_collider");

    private static readonly AccessTools.FieldRef<int> GroundLayers =
        AccessTools.StaticFieldRefAccess<int>(AccessTools.Field(typeof(Character), "s_groundRayMask"));

    private static readonly List<ContactPoint> Contacts = new();

    /// <summary>Does the game look at touches of this creature at all now?</summary>
    internal static bool Matters(Character creature)
    {
        return RuleLog.Decision("FootContacts.Matters", creature.IsOwner() && JumpTimer(creature) >= JustJumped);
    }

    internal static Footing Now(Character creature)
    {
        var now = new Footing
        {
            OnGround = Touches(creature),
            Slope = Normal(creature),
            Place = Point(creature),
            Under = Lowest(creature),
            GetsUp = StandUp(creature),
            SinceWorld = HitWorld(creature)
        };
        if (RuleLog.Due("FootContacts.Now", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FootContacts.Now", RuleLog.DetailSeconds, $"FootContacts.Now: touches={now.OnGround}");
        }

        return now;
    }

    internal static void Set(Character creature, Footing footing)
    {
        Touches(creature) = footing.OnGround;
        Normal(creature) = footing.Slope;
        Point(creature) = footing.Place;
        Lowest(creature) = footing.Under;
        StandUp(creature) = footing.GetsUp;
        HitWorld(creature) = footing.SinceWorld;
        if (RuleLog.Due("FootContacts.Set", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FootContacts.Set", RuleLog.DetailSeconds, $"FootContacts.Set: touches={footing.OnGround}");
        }
    }

    /// <summary>Expected outcome: what the game would know after this touch.</summary>
    internal static Footing Look(Character creature, Collision touch)
    {
        Footing footing = Now(creature);
        Collider other = touch.collider;
        if (other != null && (GroundLayers() & (1 << other.gameObject.layer)) != 0)
        {
            footing.SinceWorld = 0f;
        }

        int count = touch.GetContacts(Contacts);
        float feet = 0f, radius = 0f, middle = 0f;
        bool measured = false;
        for (int i = 0; i < count; i++)
        {
            Vector3 normal = Contacts[i].normal;
            normal.y = normal.y < 0f ? -normal.y : normal.y;
            if (normal.y > SteepestGround)
            {
                // most touches in a herd are from the side, so the body is measured only when it matters
                if (!measured)
                {
                    measured = true;
                    CapsuleCollider body = Body(creature);
                    feet = creature.transform.position.y;
                    radius = body.radius;
                    middle = body.transform.position.y + body.center.y;
                }

                Vector3 point = Contacts[i].point;
                if (point.y - feet < radius && point.y < middle)
                {
                    footing.Add(normal, point, other);
                }
            }
        }

        if (RuleLog.Due("FootContacts.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FootContacts.Look", RuleLog.DetailSeconds,
                $"FootContacts.Look: {creature.name}, {count} point(s), measured={measured}");
        }

        return footing;
    }

    private static AccessTools.FieldRef<Character, T> Field<T>(string name)
    {
        ModLog.Verbose($"FootContacts.Field: {name}");
        return AccessTools.FieldRefAccess<Character, T>(name);
    }

    /// <summary>What a creature stands on, as the game notes it.</summary>
    internal record struct Footing
    {
        internal float GetsUp, SinceWorld;
        internal bool OnGround;
        internal Vector3 Slope, Place;
        internal Collider Under;

        internal void Add(Vector3 normal, Vector3 point, Collider other)
        {
            if (normal.y > Slope.y || !OnGround)
            {
                GetsUp = Exactly.Same(GetsUp, NoStandUp) ? StandUpTime : GetsUp;
                OnGround = true;
                Slope = normal;
                Place = point;
                Under = other;
            }
            else
            {
                var both = Vector3.Normalize(Slope + normal);
                if (both.y > Slope.y)
                {
                    Slope = both;
                    Place = (Place + point) * Units.Half;
                }
            }

            if (RuleLog.Due("Footing.Add", RuleLog.DetailSeconds))
            {
                RuleLog.Every("Footing.Add", RuleLog.DetailSeconds, $"Footing.Add: slope {Slope.y:0.00}");
            }
        }

        internal readonly bool Same(Footing other)
        {
            bool same = OnGround == other.OnGround && Slope.Equals(other.Slope) && Place.Equals(other.Place) &&
                        ReferenceEquals(Under, other.Under);
            same = same && Exactly.Same(GetsUp, other.GetsUp) && Exactly.Same(SinceWorld, other.SinceWorld);
            return RuleLog.Decision("Footing.Same", same);
        }
    }
}
