// Echoes.cs - Has the other side read everything up to here? (NET-23)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Has the other side read everything up to here (NET-23)? Both directions keep their order, and every side answers
///     the game's sign of life. So once the answer to a later sign is here, everything before it was read. This works
///     with players who do not have the mod.
/// </summary>
internal sealed class Echoes<TConnection>
{
    private readonly Dictionary<TConnection, (long Sent, long Back)> _counts = new();

    /// <summary>A sign of life went out. Expected outcome: its number.</summary>
    internal long Sent(TConnection side)
    {
        (long sent, long back) = Of(side);
        _counts[side] = (sent + 1, back);
        if (RuleLog.Due("Echoes.Sent", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Echoes.Sent", RuleLog.DetailSeconds, $"Echoes.Sent: number {sent + 1}, answered {back}");
        }

        return sent + 1;
    }

    internal void Back(TConnection side)
    {
        _counts[side] = (Of(side).Sent, Of(side).Back + 1);

        if (RuleLog.Due("Echoes.Back", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Echoes.Back", RuleLog.DetailSeconds, $"Echoes.Back: {_counts[side].Back} of " +
                                                                $"{_counts[side].Sent} came back");
        }
    }

    internal bool IsBack(TConnection side, long number)
    {
        return RuleLog.Decision("Echoes.IsBack", Of(side).Back >= number);
    }

    internal void Clear()
    {
        if (RuleLog.Due("Echoes.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Echoes.Clear", RuleLog.DetailSeconds, $"Echoes.Clear: {_counts.Count} side(s)");
        }

        _counts.Clear();
    }

    private (long Sent, long Back) Of(TConnection side)
    {
        (long Sent, long Back) result = _counts.TryGetValue(side, out (long Sent, long Back) counts)
            ? counts
            : (0L, 0L);
        return RuleLog.Decision("Echoes.Of", result);
    }
}
