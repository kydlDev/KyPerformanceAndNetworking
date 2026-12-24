// SignsOfLife.cs - Has anything arrived from the other side since we last asked? (NET-24)

using System.Runtime.CompilerServices;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Has anything arrived from the other side since we last asked (NET-24)? The game counts only its own sign of
///     life, which waits behind all other data, so a busy but healthy connection can be ended.
/// </summary>
/// <typeparam name="TConnection">The game's object for one connection.</typeparam>
internal sealed class SignsOfLife<TConnection>
    where TConnection : class
{
    private ConditionalWeakTable<TConnection, Seen> _seen = new();

    /// <summary>Expected outcome: true when more packages have arrived than at the last question.</summary>
    internal bool Heard(TConnection connection, int packages)
    {
        bool known = _seen.TryGetValue(connection, out Seen seen);
        bool heard = known && seen.Packages != packages;
        if (known)
        {
            seen.Packages = packages;
        }
        else
        {
            _seen.Add(connection, new Seen { Packages = packages });
        }

        if (RuleLog.Due("SignsOfLife.Heard", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SignsOfLife.Heard", RuleLog.DetailSeconds, $"SignsOfLife.Heard: packages={packages} -> " +
                                                                      $"{heard}");
        }

        return heard;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"SignsOfLife.Clear: known connections forgotten={_seen != null}");
        _seen = new ConditionalWeakTable<TConnection, Seen>();
    }

    private sealed class Seen
    {
        internal int Packages { get; set; }
    }
}
