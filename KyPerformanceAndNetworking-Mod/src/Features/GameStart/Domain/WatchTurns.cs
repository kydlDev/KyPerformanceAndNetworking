// WatchTurns.cs - When is a watched folder looked at again? (C09).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.GameStart.Domain;

/// <summary>
///     When is a watched folder looked at again (C09)? Every one after a few seconds, and not all of them in the same
///     moment. Only the thread that watches uses it.
/// </summary>
internal sealed class WatchTurns
{
    internal const double PauseSeconds = 5d;
    private const int Shifts = 7;
    private readonly Dictionary<object, double> _next = new();

    /// <summary>Expected outcome: true when it is its turn; it is over with this answer.</summary>
    internal bool IsDue(object folder, double now)
    {
        bool known = _next.TryGetValue(folder, out double at);
        bool due = known && now >= at;
        if (!known)
        {
            _next[folder] = now + PauseSeconds * (_next.Count % Shifts) / Shifts;
        }
        else if (due)
        {
            _next[folder] = now + PauseSeconds;
        }
        else
        {
            // it waits
        }

        return due;
    }
}
