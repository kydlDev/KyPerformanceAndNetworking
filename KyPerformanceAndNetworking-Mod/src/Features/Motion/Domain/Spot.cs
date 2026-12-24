// Spot.cs - Three numbers: a place, a way or a speed, without the engine (MOT-02).

using System;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>Three numbers: a place, a way or a speed, without the engine (MOT-02).</summary>
internal readonly struct Spot : IEquatable<Spot>
{
    internal Spot(float x, float y, float z) => (X, Y, Z) = (x, y, z);

    internal float X { get; }

    internal float Y { get; }

    internal float Z { get; }

    internal float Length => (float)Math.Sqrt((X * X) + (Y * Y) + (Z * Z));

    public static Spot operator +(Spot one, Spot other) => new(one.X + other.X, one.Y + other.Y, one.Z + other.Z);

    public static Spot operator -(Spot one, Spot other) => new(one.X - other.X, one.Y - other.Y, one.Z - other.Z);

    public static Spot operator *(Spot one, float times) => new(one.X * times, one.Y * times, one.Z * times);

    public bool Equals(Spot other) => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);

    public override bool Equals(object obj) => obj is Spot other && Equals(other);

    public override int GetHashCode() => (X, Y, Z).GetHashCode();
}
