// WallLooks.cs - Rays from the camera to things, on all cores: does a wall end them? (REN-05)

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using Unity.Collections;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Rays from the camera to things, on all cores: does a wall end them (REN-05)? Every second ray starts where the
///     camera will be in a moment, so a thing is there before the player comes around the corner.
/// </summary>
internal static class WallLooks
{
    private const int PerCore = 64;

    // so many things on the way of one ray are looked at; without a wall among them the ray counts as free
    private const int OnTheWay = 6;
    private const float Close = 0.6f;
    private const int MostKnown = 200000;

    private static readonly Dictionary<int, bool> Walls = new();
    private static int _mask;

    /// <summary>One look at each of these things, with the answer at once.</summary>
    internal static void Ask(List<HiddenThing> things, Vector3 eye, Vector3 soon)
    {
        int count = things.Count * HiddenRules.Rays;
        if (count > 0)
        {
            _mask = _mask == 0 ? LayerMask.GetMask("piece", "static_solid", "terrain") : _mask;
            var rays = new NativeArray<RaycastCommand>(count, Allocator.TempJob);
            var hits = new NativeArray<RaycastHit>(count * OnTheWay, Allocator.TempJob);
            var what = new QueryParameters(_mask, true, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                HiddenThing thing = things[i / HiddenRules.Rays];
                Vector3 from = i % 2 == 0 ? eye : soon;
                Vector3 way = Target(thing, i % HiddenRules.Rays) - from;
                rays[i] = new RaycastCommand(from, way.normalized, what, Mathf.Max(0f, way.magnitude - Close));
            }

            RaycastCommand.ScheduleBatch(rays, hits, PerCore, OnTheWay).Complete();
            for (int i = 0; i < things.Count; i++)
            {
                float distance = Mathf.Sqrt(things[i].Box.SqrDistance(eye));
                things[i].Answer(distance < HiddenRules.Beside || IsFree(hits, i, things[i].Box), distance);
            }

            rays.Dispose();
            hits.Dispose();
        }

        if (RuleLog.Due("WallLooks.Ask", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallLooks.Ask", RuleLog.DetailSeconds, $"WallLooks.Ask: {count} ray(s), {Walls.Count} " +
                                                                  $"part(s) known");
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

    private static bool IsFree(NativeArray<RaycastHit> hits, int thing, Bounds box)
    {
        bool free = false;
        for (int ray = 0; ray < HiddenRules.Rays && !free; ray++)
        {
            free = !Ends((thing * HiddenRules.Rays + ray) * OnTheWay, hits, box);
        }

        return RuleLog.Decision("WallLooks.IsFree", free);
    }

    // a wall the thing hangs on is not in its way
    private static bool Ends(int first, NativeArray<RaycastHit> hits, Bounds box)
    {
        bool ends = false;
        for (int i = first; i < first + OnTheWay && !ends && hits[i].colliderInstanceID != 0; i++)
        {
            ends = IsWall(hits[i]) && !box.Contains(hits[i].point);
        }

        return RuleLog.Decision("WallLooks.Ends", ends);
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
