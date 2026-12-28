// WaitOrder.cs - Which cell of a book comes first? (STR-30)

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>Which cell of a book comes first (STR-30)?</summary>
internal static class WaitOrder
{
    /// <summary>The highest rank, then the nearest; the place only decides between equal ones.</summary>
    internal static Comparison<(int Rank, int Ring, (int, (int, int)) Key)> First { get; } = (one, other) =>
    {
        int order = other.Rank.CompareTo(one.Rank);
        order = order == 0 ? one.Ring.CompareTo(other.Ring) : order;
        return order == 0 ? one.Key.CompareTo(other.Key) : order;
    };
}
