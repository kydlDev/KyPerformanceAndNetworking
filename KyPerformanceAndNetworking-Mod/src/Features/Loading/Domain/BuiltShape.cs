// BuiltShape.cs - The heights a piece of ground was built from (STR-09).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     The heights a piece of ground was built from (STR-09). When only its paint changed, neither the shape for
///     walking on it nor the shape that is drawn has to be built again.
/// </summary>
internal sealed class BuiltShape
{
    private float[] _heights = { };
    private (float X, float Y, float Z) _place;

    /// <summary>Is the shape that is drawn made from these heights too?</summary>
    internal bool Drawn { get; set; }

    internal bool Matches(IReadOnlyList<float> heights, float x, float y, float z)
    {
        bool same = heights.Count == _heights.Length && _place.Equals((x, y, z));
        for (int i = 0; same && i < _heights.Length; i++)
        {
            same = Exactly.Same(heights[i], _heights[i]);
        }

        if (RuleLog.Due("BuiltShape.Matches", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuiltShape.Matches", RuleLog.DetailSeconds, $"BuiltShape.Matches: {heights.Count} " +
                                                                       $"height(s), returns {same}");
        }

        return same;
    }

    internal void Remember(IReadOnlyList<float> heights, float x, float y, float z)
    {
        if (_heights.Length != heights.Count)
        {
            _heights = new float[heights.Count];
        }

        for (int i = 0; i < _heights.Length; i++)
        {
            _heights[i] = heights[i];
        }

        _place = (x, y, z);
        Drawn = false;
        if (RuleLog.Due("BuiltShape.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuiltShape.Remember", RuleLog.DetailSeconds, $"BuiltShape.Remember: {heights.Count} " +
                                                                        $"height(s) at {x:0}/{z:0}");
        }
    }
}
