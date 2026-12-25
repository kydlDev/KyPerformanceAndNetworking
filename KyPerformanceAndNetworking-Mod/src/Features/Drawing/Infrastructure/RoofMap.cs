// RoofMap.cs - How high is the highest roof or floor over every square metre around the player? (REN-28)

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     How high is the highest roof or floor over every square metre around the player (REN-28)? Looked up once when it
///     is asked for, and again after some seconds. A grate lets the weather through, as in the game.
/// </summary>
internal static class RoofMap
{
    private const float KeepSeconds = 4f;
    private const float Above = 60f;
    private const float Far = 120f;

    // what lies on a floor does not count as below it
    private const float Slack = 0.2f;
    private const int MostCells = 20000;
    private const string Leaky = "leaky";
    private static readonly Dictionary<(int, int), (float Until, float Height)> Cells = new();
    private static int _mask;
    private static float _from;
    private static float _now;

    /// <summary>A new look at the weather begins.</summary>
    internal static void Begin(Vector3 player, float now)
    {
        _mask = _mask == 0 ? LayerMask.GetMask("Default", "static_solid", "piece") : _mask;
        _from = player.y + Above;
        _now = now;
        if (Cells.Count > MostCells)
        {
            Cells.Clear();
        }

        if (RuleLog.Due("RoofMap.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoofMap.Begin", RuleLog.DetailSeconds, $"RoofMap.Begin: {Cells.Count} square(s) known");
        }
    }

    /// <summary>Is this place below a roof or an upper floor?</summary>
    internal static bool IsBelow(float x, float y, float z)
    {
        (int, int) cell = (Mathf.FloorToInt(x), Mathf.FloorToInt(z));
        if (!Cells.TryGetValue(cell, out (float Until, float Height) known) || known.Until < _now)
        {
            known = (_now + KeepSeconds, Look(cell));
            Cells[cell] = known;
        }

        return RuleLog.Decision("RoofMap.IsBelow", y < known.Height - Slack);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RoofMap.Forget: {Cells.Count} square(s)");
        Cells.Clear();
    }

    private static float Look((int X, int Z) cell)
    {
        var from = new Vector3(cell.X + 0.5f, _from, cell.Z + 0.5f);
        bool found = Physics.Raycast(from, Vector3.down, out RaycastHit hit, Far, _mask,
            QueryTriggerInteraction.Ignore) && !hit.collider.CompareTag(Leaky);
        return RuleLog.Decision("RoofMap.Look", found ? hit.point.y : float.NegativeInfinity);
    }
}
