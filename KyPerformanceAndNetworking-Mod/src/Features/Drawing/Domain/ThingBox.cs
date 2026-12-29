// ThingBox.cs - The room a thing takes, along the directions of the world (REN-05).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>The room a thing takes, along the directions of the world (REN-05).</summary>
internal readonly record struct ThingBox
{
    private readonly Spot _center;
    private readonly Spot _half;

    internal ThingBox(Spot center, Spot half)
    {
        _center = center;
        _half = half;
        if (RuleLog.Take("ThingBox", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"ThingBox: half {half.X:0.0}/{half.Y:0.0}/{half.Z:0.0}");
        }
    }

    /// <summary>A place in it; -1 to 1 for each direction.</summary>
    internal Spot At((float X, float Y, float Z) share)
    {
        var place = new Spot(_center.X + _half.X * share.X, _center.Y + _half.Y * share.Y,
            _center.Z + _half.Z * share.Z);
        if (RuleLog.Take("ThingBox.At", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"ThingBox.At: {share}, returns {place.X:0.0}/{place.Y:0.0}/{place.Z:0.0}");
        }

        return place;
    }

    /// <summary>Metres from a place to its nearest side; 0 inside.</summary>
    internal float Distance(in Spot place)
    {
        float x = Math.Max(0f, Math.Abs(place.X - _center.X) - _half.X);
        float y = Math.Max(0f, Math.Abs(place.Y - _center.Y) - _half.Y);
        float z = Math.Max(0f, Math.Abs(place.Z - _center.Z) - _half.Z);
        float metres = (float)Math.Sqrt(x * x + y * y + z * z);
        if (RuleLog.Take("ThingBox.Distance", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"ThingBox.Distance: returns {metres:0.0}m");
        }

        return metres;
    }
}
