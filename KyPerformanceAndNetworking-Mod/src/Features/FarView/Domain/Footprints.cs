// Footprints.cs - Which spots of a zone are taken by things that already stand there (REN-18).

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.FarView.Domain;

/// <summary>
///     Round spots that are taken (REN-18): the game puts no tree where a ray from above hits a thing that was put
///     there before.
/// </summary>
internal sealed class Footprints
{
    private readonly List<(float East, float North, float Radius)> _taken = new();

    internal int Count => _taken.Count;

    internal void Add(float east, float north, float radius)
    {
        _taken.Add((east, north, radius));
        RuleLog.Verbose($"Footprints.Add: {east:0.0} {north:0.0}, radius {radius:0.00}");
    }

    internal bool Covers(float east, float north)
    {
        bool covered = _taken.Any(one => Math.Pow(one.East - east, 2) + Math.Pow(one.North - north, 2) <=
                                         one.Radius * (double)one.Radius);
        return RuleLog.Decision("Footprints.Covers", covered);
    }
}
