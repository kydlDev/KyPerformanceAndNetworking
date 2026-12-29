// HeightSpan.cs - The lowest and the highest of some heights, and when no more of them are needed (STR-39).

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     The lowest and the highest of some heights, and when no more of them are needed (STR-39). The ground around a
///     place may only differ so much; once two heights differ by more, the others cannot change that.
/// </summary>
internal record struct HeightSpan
{
    private float _high;
    private float _low;

    /// <summary>Metres between the lowest and the highest one, 0 without any.</summary>
    internal float Metres { get; private set; }

    /// <summary>Heights that were looked at.</summary>
    internal int Count { get; private set; }

    /// <summary>One more height. Expected outcome: true when the ground is too uneven already.</summary>
    internal bool Add(float height, float most)
    {
        _low = Count == 0 ? height : Math.Min(_low, height);
        _high = Count == 0 ? height : Math.Max(_high, height);
        Count++;

        // the game subtracts as double, too
        Metres = (float)((double)_high - _low);
        return RuleLog.Decision("HeightSpan.Add", Metres > most);
    }
}
