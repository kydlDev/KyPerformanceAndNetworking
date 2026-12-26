// WallLooks.cs - Rays from the camera to things, on all cores: does a wall end them? (REN-05)

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using Unity.Collections;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Rays from the camera to things, on all cores: does a wall end them (REN-05)? Every second ray starts where the
///     camera will be in a moment, so a thing is there before the player comes around the corner. A ray ends at the
///     first thing it meets; when that is no wall, it goes on from there. Asking for all things on its way at once is
///     several times slower in a large base.
/// </summary>
internal static class WallLooks
{
    private const int PerCore = 32;

    // so often a ray goes on behind a thing that is no wall; then it counts as free
    private const int MostRounds = 4;
    private const float Step = 0.05f;
    private const float Close = 0.6f;
    private const int MostKnown = 200000;

    private static readonly Dictionary<int, bool> Walls = new();
    private static readonly List<bool> Free = new();
    private static List<(int Thing, Vector3 From, Vector3 Way, float Left)> _open = new();
    private static List<(int Thing, Vector3 From, Vector3 Way, float Left)> _later = new();
    private static int _mask;

    /// <summary>One look at each of these things, with the answer at once.</summary>
    internal static void Ask(List<HiddenThing> things, Vector3 eye, Vector3 soon)
    {
        _mask = _mask == 0 ? LayerMask.GetMask("piece", "static_solid", "terrain") : _mask;
        _open.Clear();
        Free.Clear();
        for (int i = 0; i < things.Count; i++)
        {
            bool beside = things[i].Box.SqrDistance(eye) < HiddenRules.Beside * HiddenRules.Beside;
            Free.Add(beside);
            for (int ray = 0; ray < HiddenRules.Rays && !beside; ray++)
            {
                Vector3 from = ray % 2 == 0 ? eye : soon;
                Vector3 way = Target(things[i], ray) - from;
                _open.Add((i, from, way.normalized, way.magnitude - Close));
            }
        }

        int asked = _open.Count;
        for (int round = 0; round < MostRounds && _open.Count > 0; round++)
        {
            Trace(things);
        }

        _open.ForEach(ray => Free[ray.Thing] = true);
        for (int i = 0; i < things.Count; i++)
        {
            things[i].Answer(Free[i], Mathf.Sqrt(things[i].Box.SqrDistance(eye)));
        }

        if (RuleLog.Due("WallLooks.Ask", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallLooks.Ask", RuleLog.DetailSeconds, $"WallLooks.Ask: {asked} ray(s), {_open.Count} " +
                                                                  $"still open, {Walls.Count} part(s) known");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"WallLooks.Forget: {Walls.Count} part(s)");
        Walls.Clear();
    }

    private static Vector3 Target(HiddenThing thing, int ray)
    {
        (float x, float y, float z) = HiddenRules.Place(thing.Look, ray);
        return RuleLog.Decision("WallLooks.Target",
            thing.Box.center + Vector3.Scale(thing.Box.extents, new Vector3(x, y, z)));
    }

    // all open rays up to the next thing on their way
    private static void Trace(List<HiddenThing> things)
    {
        int count = _open.Count;
        var rays = new NativeArray<RaycastCommand>(count, Allocator.TempJob);
        var hits = new NativeArray<RaycastHit>(count, Allocator.TempJob);
        var what = new QueryParameters(_mask, false, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            rays[i] = new RaycastCommand(_open[i].From, _open[i].Way, what, Mathf.Max(0f, _open[i].Left));
        }

        // finished here: nothing may move or go away while the other cores look
        RaycastCommand.ScheduleBatch(rays, hits, PerCore).Complete();
        for (int i = 0; i < count; i++)
        {
            if (!Free[_open[i].Thing])
            {
                Take(_open[i], hits[i], things[_open[i].Thing].Box);
            }
        }

        rays.Dispose();
        hits.Dispose();
        (_open, _later) = (_later, _open);
        _later.Clear();
        if (RuleLog.Due("WallLooks.Trace", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallLooks.Trace", RuleLog.DetailSeconds, $"WallLooks.Trace: {count} ray(s), {_open.Count} " +
                                                                    $"go on");
        }
    }

    // a wall the thing hangs on is not in its way
    private static void Take((int Thing, Vector3 From, Vector3 Way, float Left) ray, RaycastHit hit, Bounds box)
    {
        float left = ray.Left - hit.distance - Step;
        bool met = hit.colliderInstanceID != 0;
        bool ends = met && IsWall(hit) && !box.Contains(hit.point);
        if (!ends && met && left > 0f)
        {
            _later.Add((ray.Thing, hit.point + ray.Way * Step, ray.Way, left));
        }
        else
        {
            Free[ray.Thing] = !ends;
        }

        if (RuleLog.Due("WallLooks.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallLooks.Take", RuleLog.DetailSeconds, $"WallLooks.Take: met={met}, wall={ends}, " +
                                                                   $"{left:0.0}m left");
        }
    }

    private static bool IsWall(RaycastHit hit)
    {
        if (!Walls.TryGetValue(hit.colliderInstanceID, out bool wall))
        {
            Collider part = hit.collider;
            Piece piece = part == null ? null : part.GetComponentInParent<Piece>();

            // ground and rocks have no piece and nobody looks through them
            wall = part != null && (piece == null
                ? part is MeshCollider { convex: false }
                : WallRules.Blocks(Utils.GetPrefabName(piece.gameObject)));
            if (Walls.Count >= MostKnown)
            {
                Walls.Clear();
            }

            Walls[hit.colliderInstanceID] = wall;
        }

        return RuleLog.Decision("WallLooks.IsWall", wall);
    }
}
