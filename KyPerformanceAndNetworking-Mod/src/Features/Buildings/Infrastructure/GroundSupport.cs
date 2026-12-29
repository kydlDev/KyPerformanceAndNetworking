// GroundSupport.cs - Remembers which pieces stand on which ground, so their support is not asked for again (SIM-01).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     Remembers which pieces stand on which ground (SIM-01, first part). A piece that touches the ground always has
///     full support. The game asks physics for that again on every check, because its own memory only covers pieces
///     that rest on other pieces. Here the answer holds until the piece moves or the ground there changes its shape.
/// </summary>
internal static class GroundSupport
{
    // more than the largest bases have: when the table is full it starts again, and every piece is checked again
    private const int MostPieces = 400000;

    // a piece on a rock has full support without touching ground: do not look for ground again on each check
    private const float LookAgainSeconds = 30f;
    private static readonly Collider[] Found = new Collider[128];
    private static readonly Dictionary<int, Stamp> Stamps = new();
    private static readonly GroundNumbers Numbers = new();
    private static int _mask;

    /// <summary>This piece of ground was built again.</summary>
    internal static Action<Heightmap> Rebuilt { get; set; }

    /// <summary>Another number than before when the ground there has changed its shape.</summary>
    internal static int RevisionAt(Vector3 place)
    {
        return RuleLog.Decision("GroundSupport.RevisionAt", Numbers.At(place.x, place.z));
    }

    /// <summary>This ground has changed its shape: every answer remembered there is void.</summary>
    internal static void GroundChanged(Heightmap ground)
    {
        // the far picture of the land carries nothing
        if (ground.GetComponent<MeshCollider>() != null)
        {
            Vector3 middle = ground.transform.position;
            Numbers.Raise(middle.x, middle.z, ground.m_width * ground.m_scale * Units.Half);
        }

        Rebuilt?.Invoke(ground);
        if (RuleLog.Due("GroundSupport.GroundChanged", RuleLog.StatusSeconds))
        {
            RuleLog.Every("GroundSupport.GroundChanged", RuleLog.StatusSeconds,
                $"GroundSupport.GroundChanged: {ground.name} at {ground.transform.position}");
        }
    }

    /// <summary>
    ///     Does the piece still stand on the same, unchanged ground with the same support?
    /// </summary>
    internal static bool Holds(WearNTear piece, float support)
    {
        bool holds = Stamps.TryGetValue(piece.GetInstanceID(), out Stamp stamp) && stamp.Ground != null &&
                     stamp.Revision == RevisionAt(stamp.Position) && Exactly.Same(stamp.Support, support);
        holds = holds && stamp.Ground.enabled && stamp.Ground.gameObject.activeInHierarchy &&
                stamp.Position == piece.transform.position;
        if (RuleLog.Due("GroundSupport.Holds", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSupport.Holds", RuleLog.DetailSeconds,
                $"GroundSupport.Holds: {piece.name} -> {holds}, known={Stamps.Count}");
        }

        return holds;
    }

    /// <summary>
    ///     The game has just checked the piece and gave it full support: is that because of ground? Expected outcome:
    ///     true when ground was found and remembered.
    /// </summary>
    internal static bool Remember(WearNTear piece, float support)
    {
        int id = piece.GetInstanceID();
        int revision = RevisionAt(piece.transform.position);
        bool due = !Stamps.TryGetValue(id, out Stamp last) || last.Revision != revision ||
                   last.Ground != null || Time.time >= last.LookAgainAt;
        Collider ground = due ? FindGround(piece) : null;
        if (due)
        {
            if (Stamps.Count >= MostPieces)
            {
                Stamps.Clear();
            }

            Stamps[id] = new Stamp(ground, piece.transform.position, support, revision,
                Time.time + LookAgainSeconds);
        }

        if (RuleLog.Due("GroundSupport.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSupport.Remember", RuleLog.DetailSeconds,
                $"GroundSupport.Remember: {piece.name}, looked={due}, on ground={ground != null}");
        }

        return ground != null;
    }

    /// <summary>The piece is gone; it leaves the table.</summary>
    internal static void Gone(WearNTear piece)
    {
        bool known = Stamps.Remove(piece.GetInstanceID());
        if (RuleLog.Due("GroundSupport.Gone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSupport.Gone", RuleLog.DetailSeconds, $"GroundSupport.Gone: {piece.name}, " +
                                                                       $"known={known}, {Stamps.Count} left");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"GroundSupport.Forget: {Stamps.Count} piece(s)");
        Stamps.Clear();
    }

    // the same boxes and the same conditions as the game's own check, but only ground counts
    private static Collider FindGround(WearNTear piece)
    {
        Collider ground = null;
        _mask = _mask != 0 ? _mask : LayerMask.GetMask("terrain");
        foreach ((Vector3 at, Vector3 half, Quaternion turn) in PieceBoxes.Of(piece))
        {
            int hits = Physics.OverlapBoxNonAlloc(at, half, Found, turn, _mask);
            for (int i = 0; i < hits && ground == null; i++)
            {
                ground = IsGround(Found[i]) ? Found[i] : null;
            }
        }

        if (RuleLog.Due("GroundSupport.FindGround", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSupport.FindGround", RuleLog.DetailSeconds,
                $"GroundSupport.FindGround: {piece.name} -> {ground != null}");
        }

        return ground;
    }

    // only ground that tells us about a change: other solid things on this layer can move or break
    private static bool IsGround(Collider found)
    {
        bool result = !found.isTrigger && found.attachedRigidbody == null && found.GetComponent<Heightmap>() != null;
        return RuleLog.Decision("GroundSupport.IsGround", result);
    }

    private readonly record struct Stamp
    {
        internal Stamp(Collider ground, Vector3 position, float support, int revision, float lookAgainAt)
        {
            Ground = ground;
            Position = position;
            Support = support;
            Revision = revision;
            LookAgainAt = lookAgainAt;
            if (RuleLog.Due("GroundSupport.Stamp", RuleLog.DetailSeconds))
            {
                RuleLog.Every("GroundSupport.Stamp", RuleLog.DetailSeconds,
                    $"GroundSupport.Stamp: support={support:0.0}, revision={revision}");
            }
        }

        internal Collider Ground { get; }

        internal Vector3 Position { get; }

        internal float Support { get; }

        internal int Revision { get; }

        internal float LookAgainAt { get; }
    }
}
