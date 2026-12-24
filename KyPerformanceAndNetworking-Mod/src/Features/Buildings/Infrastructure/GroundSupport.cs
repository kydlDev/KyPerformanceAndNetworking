// GroundSupport.cs - Remembers which pieces stand on which ground, so their support is not asked for again (SIM-01).

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     Remembers which pieces stand on which ground (SIM-01, first part). A piece that touches the ground always has
///     full support. The game asks physics for that again on every check, because its own memory only covers pieces
///     that rest on other pieces. Here the answer holds until the piece moves or any ground changes its shape.
/// </summary>
internal static class GroundSupport
{
    // object numbers are never used twice in a session: the table starts again before it grows without end
    private const int MostPieces = 100000;

    // a piece on a rock has full support without touching ground: do not look for ground again on each check
    private const float LookAgainSeconds = 30f;
    private static readonly Collider[] Found = new Collider[128];
    private static readonly Dictionary<int, Stamp> Stamps = new();
    private static readonly FieldInfo Bounds = AccessTools.Field(typeof(WearNTear), "m_bounds");
    private static readonly System.Type Bound = AccessTools.Inner(typeof(WearNTear), "BoundData");
    private static readonly FieldInfo Place = AccessTools.Field(Bound, "m_pos");
    private static readonly FieldInfo Turn = AccessTools.Field(Bound, "m_rot");
    private static readonly FieldInfo Half = AccessTools.Field(Bound, "m_size");
    private static int _groundRevision;

    /// <summary>Some ground has changed its shape: every remembered answer is void.</summary>
    internal static void GroundChanged()
    {
        _groundRevision++;
        if (RuleLog.Due("GroundSupport.GroundChanged", RuleLog.StatusSeconds))
        {
            RuleLog.Every("GroundSupport.GroundChanged", RuleLog.StatusSeconds,
                $"GroundSupport.GroundChanged: revision={_groundRevision}");
        }
    }

    /// <summary>
    ///     Does the piece still stand on the same, unchanged ground with the same support?
    /// </summary>
    internal static bool Holds(WearNTear piece, float support)
    {
        bool holds = Stamps.TryGetValue(piece.GetInstanceID(), out Stamp stamp) && stamp.Ground != null &&
                     stamp.Revision == _groundRevision && stamp.Support.Equals(support) && stamp.Ground.enabled &&
                     stamp.Ground.gameObject.activeInHierarchy && stamp.Position == piece.transform.position;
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
        bool due = !Stamps.TryGetValue(id, out Stamp last) || last.Revision != _groundRevision ||
                   last.Ground != null || Time.time >= last.LookAgainAt;
        Collider ground = due ? FindGround(piece) : null;
        if (due)
        {
            if (Stamps.Count >= MostPieces)
            {
                Stamps.Clear();
            }

            Stamps[id] = new Stamp(ground, piece.transform.position, support, _groundRevision,
                Time.time + LookAgainSeconds);
        }

        if (RuleLog.Due("GroundSupport.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSupport.Remember", RuleLog.DetailSeconds,
                $"GroundSupport.Remember: {piece.name}, looked={due}, on ground={ground != null}");
        }

        return ground != null;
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
        int mask = LayerMask.GetMask("terrain");
        foreach (object bound in (IEnumerable)Bounds.GetValue(piece) ?? Enumerable.Empty<object>())
        {
            int hits = Physics.OverlapBoxNonAlloc((Vector3)Place.GetValue(bound), (Vector3)Half.GetValue(bound), Found,
                (Quaternion)Turn.GetValue(bound), mask);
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
    private static bool IsGround(Collider found) =>
        !found.isTrigger && found.attachedRigidbody == null && found.GetComponent<Heightmap>() != null;

    private readonly struct Stamp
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
