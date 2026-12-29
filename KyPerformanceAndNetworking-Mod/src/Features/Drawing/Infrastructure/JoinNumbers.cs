// JoinNumbers.cs - All numbers of the joined models of a block of buildings (REN-15).

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     All numbers of the joined models of a block of buildings (REN-15). The lists are longer than what is used of
///     them, because they are used again for other blocks.
/// </summary>
internal sealed class JoinNumbers
{
    internal uint[] Words { get; set; }

    internal int WordCount { get; set; }

    /// <summary>Corners of models with many points.</summary>
    internal uint[] Large { get; set; }

    internal int LargeCount { get; set; }

    /// <summary>Corners of models with few points.</summary>
    internal ushort[] Small { get; set; }

    internal int SmallCount { get; set; }
}
