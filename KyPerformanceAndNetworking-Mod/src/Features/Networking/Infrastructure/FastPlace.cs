// FastPlace.cs - Where a thing is, how it is turned and how fast it is (NET-12).

using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Where a thing is, how it is turned and how fast it is (NET-12).</summary>
internal record struct FastPlace
{
    internal Vector3 Place, Turn, Speed;
}
