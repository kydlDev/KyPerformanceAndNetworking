// LookMemory.cs - Which health and snow each building piece showed last (SIM-04).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     Which health and snow each building piece showed last (SIM-04). The game sets the same look again on every
///     check; a piece with the same two numbers looks the same.
/// </summary>
internal sealed class LookMemory
{
    // object numbers are never used twice in a session: the table starts again before it grows without end
    private const int MostPieces = 400000;
    private readonly Dictionary<int, KeyValuePair<float, float>> _shown = new();

    internal int Count => _shown.Count;

    /// <summary>
    ///     Must the look be set? Expected outcome: true for new or different numbers, which are remembered.
    /// </summary>
    internal bool IsNew(int id, float health, float snow)
    {
        bool same = _shown.TryGetValue(id, out KeyValuePair<float, float> last) && Exactly.Same(last.Key, health) &&
                    Exactly.Same(last.Value, snow);
        if (!same)
        {
            if (_shown.Count >= MostPieces)
            {
                _shown.Clear();
            }

            _shown[id] = new KeyValuePair<float, float>(health, snow);
        }

        if (RuleLog.Due("LookMemory.IsNew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LookMemory.IsNew", RuleLog.DetailSeconds,
                $"LookMemory.IsNew: id={id}, health={health:0.00}, snow={snow:0.00} -> {!same}");
        }

        return !same;
    }

    /// <summary>The piece is gone.</summary>
    internal void Drop(int id)
    {
        bool known = _shown.Remove(id);
        if (RuleLog.Due("LookMemory.Drop", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LookMemory.Drop", RuleLog.DetailSeconds, $"LookMemory.Drop: known={known}, {Count} left");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"LookMemory.Clear: forgets {_shown.Count} piece(s)");
        _shown.Clear();
    }
}
