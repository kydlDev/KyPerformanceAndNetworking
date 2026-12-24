// ZoneSteps.cs - Did a player step into another zone? (OWN-02)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Did a player step into another zone (OWN-02)? Then there are things around him that nobody takes care of yet,
///     and they stand still until somebody does.
/// </summary>
internal sealed class ZoneSteps<TPlayer>
{
    private readonly Dictionary<TPlayer, (int X, int Y)> _zones = new();

    /// <summary>Expected outcome: false the first time, because the round looks at everybody anyway.</summary>
    internal bool Stepped(TPlayer player, int x, int y)
    {
        bool known = _zones.TryGetValue(player, out (int X, int Y) before);
        bool stepped = known && before != (x, y);
        _zones[player] = (x, y);
        if (RuleLog.Due("ZoneSteps.Stepped", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneSteps.Stepped", RuleLog.DetailSeconds, $"ZoneSteps.Stepped: {x}/{y}, returns {stepped}");
        }

        return stepped;
    }

    internal void Left(TPlayer player)
    {
        _zones.Remove(player);

        if (RuleLog.Due("ZoneSteps.Left", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneSteps.Left", RuleLog.DetailSeconds, $"ZoneSteps.Left: {player}, {_zones.Count} left");
        }
    }

    internal void Clear()
    {
        if (RuleLog.Due("ZoneSteps.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneSteps.Clear", RuleLog.DetailSeconds, $"ZoneSteps.Clear: {_zones.Count} player(s)");
        }

        _zones.Clear();
    }
}
