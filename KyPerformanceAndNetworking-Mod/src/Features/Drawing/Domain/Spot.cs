// Spot.cs - A place or a direction, for code that runs without the engine and on other threads (REN-05).

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>A place or a direction, for code that runs without the engine and on other threads (REN-05).</summary>
internal readonly record struct Spot
{
    internal readonly float X;
    internal readonly float Y;
    internal readonly float Z;

    internal Spot(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
        if (RuleLog.Take("Spot", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"Spot: {x:0.0}/{y:0.0}/{z:0.0}");
        }
    }

    internal float Dot(in Spot other)
    {
        float result = X * other.X + Y * other.Y + Z * other.Z;
        if (RuleLog.Take("Spot.Dot", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"Spot.Dot: returns {result:0.00}");
        }

        return result;
    }
}
