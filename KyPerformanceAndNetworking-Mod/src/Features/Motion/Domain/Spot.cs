// Spot.cs - Three numbers: a place, a way or a speed, without the engine (MOT-02).

using System;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>Three numbers: a place, a way or a speed, without the engine (MOT-02).</summary>
internal readonly struct Spot : IEquatable<Spot>
{
    internal Spot(float x, float y, float z)
    {
        (X, Y, Z) = (x, y, z);

        if (RuleLog.Due("Spot.Spot", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Spot.Spot", RuleLog.DetailSeconds, $"Spot.Spot: {x:0.00}/{y:0.00}/{z:0.00}");
        }
    }

    internal float X { get; }

    internal float Y { get; }

    internal float Z { get; }

    internal float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);

    public static Spot operator +(Spot one, Spot other)
    {
        return new Spot(one.X + other.X, one.Y + other.Y, one.Z + other.Z);
    }

    public static Spot operator -(Spot one, Spot other)
    {
        return new Spot(one.X - other.X, one.Y - other.Y, one.Z - other.Z);
    }

    public static Spot operator *(Spot one, float times)
    {
        return new Spot(one.X * times, one.Y * times, one.Z * times);
    }

    public bool Equals(Spot other)
    {
        return RuleLog.Decision("Spot.Equals", X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z));
    }

    public override bool Equals(object obj)
    {
        return RuleLog.Decision("Spot.Equals", obj is Spot other && Equals(other));
    }

    public override int GetHashCode()
    {
        return RuleLog.Decision("Spot.GetHashCode", (X, Y, Z).GetHashCode());
    }
}
