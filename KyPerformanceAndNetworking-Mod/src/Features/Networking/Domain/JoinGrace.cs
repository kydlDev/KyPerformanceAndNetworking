// JoinGrace.cs - A player who is still loading the world is not thrown out for being silent (NET-17).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     A player who is still loading the world is not thrown out for being silent (NET-17). Once his character is
///     there, the game's own limit counts again.
/// </summary>
/// <typeparam name="TPeer">The game's object for one connection.</typeparam>
internal sealed class JoinGrace<TPeer>
    where TPeer : class
{
    /// <summary>Seconds of silence kept for a loading player; the game ends a connection at 30.</summary>
    internal const float HeldAt = 25f;

    /// <summary>Seconds after which a loading player gets no more extra time.</summary>
    internal const float Longest = 300f;

    private readonly Dictionary<TPeer, float> _since = new();

    /// <summary>
    ///     The silence that should count. Expected outcome: never more than was measured, and exactly that for a player
    ///     in the world or one who has been loading for too long.
    /// </summary>
    internal float Silence(TPeer peer, bool inWorld, float measured, float now)
    {
        if (inWorld)
        {
            _since.Remove(peer);
        }
        else if (!_since.ContainsKey(peer))
        {
            _since[peer] = now - measured;
        }
        else
        {
            // his loading time is already running
        }

        bool held = !inWorld && measured > HeldAt && now - _since[peer] <= Longest;
        float silence = held ? HeldAt : measured;
        if (RuleLog.Due("JoinGrace.Silence", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JoinGrace.Silence", RuleLog.DetailSeconds,
                $"JoinGrace.Silence: in world={inWorld}, measured={measured:0}s -> {silence:0}s");
        }

        return silence;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"JoinGrace.Clear: forgets {_since.Count} player(s)");
        _since.Clear();
    }
}
