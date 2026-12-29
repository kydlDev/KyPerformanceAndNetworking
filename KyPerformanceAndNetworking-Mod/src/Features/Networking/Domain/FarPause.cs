// FarPause.cs - When do the changes of far, still things go to a player? (NET-25)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     When do the changes of far, still things go to a player (NET-25)? They wait for a moment that comes every 0.4
///     seconds, so several changes of the same thing go in one message.
/// </summary>
internal sealed class FarPause
{
    /// <summary>Nearer than this nothing waits, in metres.</summary>
    internal const float FarMetres = 80f;

    /// <summary>The longest wait, in seconds.</summary>
    internal const double Seconds = 0.4d;

    // a turn can have several packets, and all of them belong to the same moment
    private const double OpenSeconds = 0.04d;

    private readonly Dictionary<long, double> _opened = new();

    /// <summary>May everything go to this player now?</summary>
    internal bool IsOpen(long player, double now)
    {
        bool known = _opened.TryGetValue(player, out double at);
        bool opens = !known || now - at >= Seconds || now < at;
        if (opens)
        {
            _opened[player] = now;
        }

        return RuleLog.Decision("FarPause.IsOpen", opens || now - at <= OpenSeconds);
    }

    /// <summary>
    ///     Expected outcome: true only for a still thing far away that he knows, with the owner he knows.
    /// </summary>
    /// <param name="metres">To the player.</param>
    /// <param name="still">Is it something that was built?</param>
    /// <param name="known">Does he have it, and with this owner?</param>
    /// <param name="forced">Has somebody asked that he gets it now?</param>
    internal static bool Waits(float metres, bool still, bool known, bool forced)
    {
        return RuleLog.Decision("FarPause.Waits", metres > FarMetres && still && known && !forced);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"FarPause.Clear: {_opened.Count} player(s)");
        _opened.Clear();
    }
}
