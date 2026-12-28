// RoofMap.cs - The roofs and floors around the player, looked up some squares at a time (REN-28).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using Unity.Collections;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The roofs and floors around the player, looked up some squares at a time (REN-28). The engine looks for them on
///     all its cores. A square whose highest thing is no roof, such as a torch on a roof, is asked again from there
///     down.
/// </summary>
internal static class RoofMap
{
    private const int PerLook = 192;
    private const int PerCore = 32;
    private const float Above = 60f;
    private const float Far = 120f;
    private const float Below = 0.02f;
    private const int MostThings = 6;
    private const string Leaky = "leaky";

    private static readonly RoofGrid Grid = new();
    private static readonly Queue<((int X, int Z) Square, float From, int Things)> Again = new();
    private static readonly List<((int X, int Z) Square, float From, int Things)> Asked = new();
    private static int _mask;
    private static int _next;
    private static Vector3 _last;

    /// <summary>The next squares; after a jump to another place all of them at once.</summary>
    internal static void Begin(Vector3 player)
    {
        _mask = _mask == 0 ? LayerMask.GetMask("Default", "static_solid", "piece") : _mask;
        bool jumped = (player - _last).sqrMagnitude > RoofGrid.Reach * RoofGrid.Reach / 4f;
        _last = player;
        int turns = jumped ? RoofGrid.Squares / PerLook + 1 : 1;
        for (int i = 0; i < turns; i++)
        {
            Ask(player);
        }

        if (RuleLog.Due("RoofMap.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoofMap.Begin", RuleLog.DetailSeconds, $"RoofMap.Begin: {turns} turn(s), {Again.Count} " +
                                                                  $"again");
        }
    }

    /// <summary>Is this place below a roof or an upper floor?</summary>
    internal static bool IsBelow(float x, float y, float z)
    {
        return RuleLog.Decision("RoofMap.IsBelow", Grid.IsBelow(x, y, z));
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RoofMap.Forget: {Again.Count} square(s) open");
        Grid.Clear();
        Again.Clear();
        _last = Vector3.positiveInfinity;
    }

    private static void Ask(Vector3 player)
    {
        Asked.Clear();
        while (Asked.Count < PerLook)
        {
            if (Again.Count > 0)
            {
                Asked.Add(Again.Dequeue());
            }
            else
            {
                Asked.Add((RoofGrid.Square(_next % RoofGrid.Squares, player.x, player.z), player.y + Above, 0));
                _next++;
            }
        }

        _next %= RoofGrid.Squares;
        var rays = new NativeArray<RaycastCommand>(PerLook, Allocator.TempJob);
        var hits = new NativeArray<RaycastHit>(PerLook, Allocator.TempJob);
        var what = new QueryParameters(_mask, false, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < PerLook; i++)
        {
            var from = new Vector3(Asked[i].Square.X + 0.5f, Asked[i].From, Asked[i].Square.Z + 0.5f);
            rays[i] = new RaycastCommand(from, Vector3.down, what, Far);
        }

        // finished here: nothing may move or go away while the other cores look
        RaycastCommand.ScheduleBatch(rays, hits, PerCore).Complete();
        for (int i = 0; i < PerLook; i++)
        {
            Take(Asked[i], hits[i]);
        }

        rays.Dispose();
        hits.Dispose();
        if (RuleLog.Due("RoofMap.Ask", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoofMap.Ask", RuleLog.DetailSeconds, $"RoofMap.Ask: {PerLook} square(s), next {_next}");
        }
    }

    private static void Take(((int X, int Z) Square, float From, int Things) asked, RaycastHit hit)
    {
        Collider part = hit.collider;
        bool roof = part != null && Covers(part);
        if (roof || part == null || asked.Things >= MostThings)
        {
            Grid.Put(asked.Square, roof ? hit.point.y : float.NegativeInfinity);
        }
        else
        {
            Again.Enqueue((asked.Square, hit.point.y - Below, asked.Things + 1));
        }

        if (RuleLog.Due("RoofMap.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoofMap.Take", RuleLog.DetailSeconds, $"RoofMap.Take: {asked.Square}, roof={roof}, below " +
                                                                 $"{asked.Things} thing(s)");
        }
    }

    private static bool Covers(Collider part)
    {
        bool leaks = part.CompareTag(Leaky);
        WearNTear piece = leaks ? part.GetComponentInParent<WearNTear>() : null;
        bool grate = piece != null && piece.m_materialType == WearNTear.MaterialType.Iron;
        Vector3 size = part.bounds.size;
        return RuleLog.Decision("RoofMap.Covers", RoofRules.Covers(leaks, grate, (size.x, size.y, size.z)));
    }
}
