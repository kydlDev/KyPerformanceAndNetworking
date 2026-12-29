// NeighbourSupport.cs - Remembers what holds a piece up, so physics is only asked again when something changed
// (SIM-01).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     Remembers what holds a piece up, so physics is only asked again when something changed (SIM-01). The game has
///     such a memory only for pieces that rest on a stronger one below them. A piece that is held from above or from
///     the side, or that leans on rock, is searched for again in every round. The answer can only be another one when
///     something it touches is gone, moved or has another support, or when something was added or the ground changed;
///     each of these is looked at here.
/// </summary>
internal static class NeighbourSupport
{
    // more than the largest bases have: when the table is full it starts again, and every piece is checked again
    private const int MostPieces = 400000;

    // things that are not building pieces, like a rock that is loaded late, can only add support
    private const float LongestSeconds = 30f;

    private static readonly AccessTools.FieldRef<WearNTear, List<float>> GameMemory =
        AccessTools.FieldRefAccess<WearNTear, List<float>>("m_supportValue");

    private static readonly Func<WearNTear, float> SupportOf =
        AccessTools.MethodDelegate<Func<WearNTear, float>>(AccessTools.Method(typeof(WearNTear), "GetSupport"));

    private static readonly Collider[] Found = new Collider[128];
    private static readonly Dictionary<int, Stamp> Stamps = new();
    private static readonly List<Touch> Touching = new();

    // made once, not for each of thousands of pieces in a second
    private static readonly Predicate<Touch> Same = IsSame;

    /// <summary>Is everything as it was when the game checked the piece?</summary>
    internal static bool Holds(WearNTear piece, float support, int groundRevision)
    {
        Vector3 place = piece.transform.position;
        bool holds = Stamps.TryGetValue(piece.GetInstanceID(), out Stamp stamp) && NewPieces.Works &&
                     stamp.Until > Time.time && Exactly.Same(stamp.Support, support);
        holds = holds && stamp.Place == place && stamp.GroundRevision == groundRevision;
        holds = holds && stamp.Added == NewPieces.NumberAt(place) && Array.TrueForAll(stamp.Touches, Same);
        if (RuleLog.Due("NeighbourSupport.Holds", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NeighbourSupport.Holds", RuleLog.DetailSeconds, $"NeighbourSupport.Holds: {piece.name} -> " +
                                                                           $"{holds}, known={Stamps.Count}");
        }

        return holds;
    }

    /// <summary>
    ///     The game has just checked the piece. Expected outcome: true when all it touches is remembered.
    /// </summary>
    internal static bool Remember(WearNTear piece, float support, int groundRevision)
    {
        // the game's own memory answers the next check without physics
        bool gameKnows = HasMore(GameMemory(piece), support);
        bool takes = !gameKnows && NewPieces.Works && Collect(piece);
        if (takes)
        {
            Vector3 place = piece.transform.position;
            Stamp stamp = StampOf(piece.GetInstanceID());
            Touching.CopyTo(stamp.Touches);
            stamp.Support = support;
            stamp.Place = place;
            stamp.Added = NewPieces.NumberAt(place);
            stamp.GroundRevision = groundRevision;
            stamp.Until = Time.time + LongestSeconds;
        }

        // a piece names its neighbours, and they name theirs: one that stays here keeps a whole base in memory that is
        // long gone (18,609 pieces, found on 2026-12-28)
        int touches = Touching.Count;
        Touching.Clear();
        if (RuleLog.Due("NeighbourSupport.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NeighbourSupport.Remember", RuleLog.DetailSeconds, $"NeighbourSupport.Remember: " +
                                                                              $"{piece.name}, the game " +
                                                                              $"knows={gameKnows}, " +
                                                                              $"remembered={takes}, touches={touches}");
        }

        return takes;
    }

    // every piece is asked again after half a minute, and nearly always touches as many things as before
    private static Stamp StampOf(int piece)
    {
        bool known = Stamps.TryGetValue(piece, out Stamp stamp);
        if (!known)
        {
            if (Stamps.Count >= MostPieces)
            {
                Stamps.Clear();
            }

            Stamps[piece] = stamp = new Stamp();
        }

        if (stamp.Touches.Length != Touching.Count)
        {
            stamp.Touches = new Touch[Touching.Count];
        }

        if (RuleLog.Due("NeighbourSupport.StampOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NeighbourSupport.StampOf", RuleLog.DetailSeconds, $"NeighbourSupport.StampOf: " +
                                                                             $"known={known}, room for " +
                                                                             $"{stamp.Touches.Length}");
        }

        return stamp;
    }

    private static bool HasMore(List<float> values, float support)
    {
        bool more = false;
        for (int i = 0; !more && i < values.Count; i++)
        {
            more = values[i] > support;
        }

        return RuleLog.Decision("NeighbourSupport.HasMore", more);
    }

    /// <summary>A neighbour was placed or fell: the game clears its own memory too.</summary>
    internal static void Drop(WearNTear piece)
    {
        bool known = Stamps.Remove(piece.GetInstanceID());
        if (RuleLog.Due("NeighbourSupport.Drop", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NeighbourSupport.Drop", RuleLog.DetailSeconds, $"NeighbourSupport.Drop: {piece.name}, " +
                                                                          $"known={known}");
        }
    }

    /// <summary>The piece is gone; it leaves the table.</summary>
    internal static void Gone(WearNTear piece)
    {
        bool known = Stamps.Remove(piece.GetInstanceID());
        if (RuleLog.Due("NeighbourSupport.Gone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NeighbourSupport.Gone", RuleLog.DetailSeconds, $"NeighbourSupport.Gone: {piece.name}, " +
                                                                          $"known={known}, {Stamps.Count} left");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"NeighbourSupport.Forget: {Stamps.Count} piece(s)");
        Stamps.Clear();
        Touching.Clear();
    }

    // the same boxes, layers and conditions as in the game's check; false when there are more than fit
    private static bool Collect(WearNTear piece)
    {
        Touching.Clear();
        bool complete = true;
        foreach ((Vector3 at, Vector3 half, Quaternion turn) in PieceBoxes.Of(piece))
        {
            int hits = Physics.OverlapBoxNonAlloc(at, half, Found, turn, PieceBoxes.Mask);
            complete &= hits < Found.Length;
            for (int i = 0; i < hits; i++)
            {
                if (Counts(Found[i], piece))
                {
                    Touching.Add(TouchOf(Found[i]));
                }
            }
        }

        if (RuleLog.Due("NeighbourSupport.Collect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NeighbourSupport.Collect", RuleLog.DetailSeconds, $"NeighbourSupport.Collect: " +
                                                                             $"{piece.name} touches " +
                                                                             $"{Touching.Count}, complete={complete}");
        }

        return complete;
    }

    private static bool Counts(Collider found, WearNTear piece)
    {
        bool result = found.attachedRigidbody == null && !found.isTrigger &&
                      !found.transform.IsChildOf(piece.transform);
        return RuleLog.Decision("NeighbourSupport.Counts", result);
    }

    private static Touch TouchOf(Collider found)
    {
        WearNTear other = found.GetComponentInParent<WearNTear>();
        var touch = new Touch
        {
            Thing = found,
            Piece = other,
            IsPiece = other != null,
            Place = found.transform.position,
            Support = other != null ? SupportOf(other) : 0f,
            Supports = other != null && other.m_supports
        };
        if (RuleLog.Due("NeighbourSupport.TouchOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NeighbourSupport.TouchOf", RuleLog.DetailSeconds, $"NeighbourSupport.TouchOf: " +
                                                                             $"{found.name}, a " +
                                                                             $"piece={touch.IsPiece}, " +
                                                                             $"support={touch.Support:0.0}");
        }

        return touch;
    }

    private static bool IsSame(Touch touch)
    {
        bool stands = touch.Thing != null && touch.Thing.enabled && touch.Thing.gameObject.activeInHierarchy &&
                      touch.Thing.transform.position == touch.Place;
        bool result = stands && (!touch.IsPiece || IsSamePiece(touch));
        return RuleLog.Decision("NeighbourSupport.IsSame", result);
    }

    private static bool IsSamePiece(Touch touch)
    {
        bool result = touch.Piece != null && touch.Piece.m_supports == touch.Supports &&
                      Exactly.Same(SupportOf(touch.Piece), touch.Support);
        return RuleLog.Decision("NeighbourSupport.IsSamePiece", result);
    }

    private sealed class Stamp
    {
        internal int Added { get; set; }
        internal int GroundRevision { get; set; }
        internal Vector3 Place { get; set; }
        internal float Support { get; set; }
        internal Touch[] Touches { get; set; } = Array.Empty<Touch>();
        internal float Until { get; set; }
    }

    private record struct Touch
    {
        internal bool IsPiece;
        internal WearNTear Piece;
        internal Vector3 Place;
        internal float Support;
        internal bool Supports;
        internal Collider Thing;
    }
}
