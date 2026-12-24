// SnapPoints.cs - Every near piece gives its snap points once, not once per collider (SIM-24).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Panels.Infrastructure;

/// <summary>
///     Every near piece gives its snap points once (SIM-24). The game adds them again for every collider of the piece
///     and searches them again in every frame. The nearest point is the same.
/// </summary>
internal static class SnapPoints
{
    // what a piece looks like is read again after this time
    private const float KeepSeconds = 5f;

    private static readonly Dictionary<Collider, Piece> Owners = new();
    private static readonly Dictionary<Piece, Transform[]> Known = new();
    private static readonly HashSet<Piece> Seen = new();
    private static readonly List<Transform> Found = new();
    private static float _readAt;
    private static bool _checking;

    /// <summary>Expected outcome: true when the lists were filled here.</summary>
    internal static bool TryFill(Vector3 point, float radius, List<Transform> points, List<Piece> pieces,
        Collider[] room, int layers)
    {
        bool own = !_checking && layers != 0;
        if (own)
        {
            if (Time.time - _readAt > KeepSeconds || Time.time < _readAt)
            {
                Forget();
                _readAt = Time.time;
            }

            int first = points.Count;
            Seen.Clear();
            int count = Physics.OverlapSphereNonAlloc(point, radius, room, layers);
            for (int i = 0; i < count; i++)
            {
                Add(room[i], points, pieces);
            }

            PanelsFeature.Snapping.Counter.Count(true);
            if (CheckMode.On)
            {
                Check(point, radius, points.Skip(first));
            }
        }

        if (RuleLog.Due("SnapPoints.TryFill", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SnapPoints.TryFill", RuleLog.DetailSeconds, $"SnapPoints.TryFill: {Seen.Count} piece(s), " +
                                                                       $"{points.Count} point(s), own={own}");
        }

        return own;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SnapPoints.Forget: {Owners.Count} collider(s), {Known.Count} piece(s)");
        Owners.Clear();
        Known.Clear();
        Seen.Clear();
    }

    private static void Add(Collider part, List<Transform> points, List<Piece> pieces)
    {
        if (!Owners.TryGetValue(part, out Piece piece))
        {
            piece = part.GetComponentInParent<Piece>();
            Owners[part] = piece;
        }

        if (piece != null && Seen.Add(piece))
        {
            foreach (Transform snap in Of(piece))
            {
                if (snap != null)
                {
                    points.Add(snap);
                }
            }

            pieces.Add(piece);
        }

        if (RuleLog.Due("SnapPoints.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SnapPoints.Add", RuleLog.DetailSeconds, $"SnapPoints.Add: {part.name}, {points.Count} " +
                                                                   $"point(s)");
        }
    }

    private static Transform[] Of(Piece piece)
    {
        if (!Known.TryGetValue(piece, out Transform[] snaps))
        {
            Found.Clear();
            piece.GetSnapPoints(Found);
            snaps = Found.ToArray();
            Known[piece] = snaps;
        }

        if (RuleLog.Due("SnapPoints.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SnapPoints.Of", RuleLog.DetailSeconds, $"SnapPoints.Of: {piece.name}, {snaps.Length} " +
                                                                  $"point(s)");
        }

        return snaps;
    }

    private static void Check(Vector3 point, float radius, IEnumerable<Transform> ours)
    {
        var points = new List<Transform>();
        _checking = true;
        try
        {
            Piece.GetSnapPoints(point, radius, points, new List<Piece>());
        }
        finally
        {
            _checking = false;
        }

        bool same = points.Distinct().SequenceEqual(ours);
        PanelsFeature.Snapping.Compare(same, $"snap points at {point}, the game has {points.Count}");
        if (RuleLog.Due("SnapPoints.Check", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SnapPoints.Check", RuleLog.DetailSeconds, $"SnapPoints.Check: same={same}");
        }
    }
}
