// AskTurns.cs - Something waits for an answer: may it ask in this frame? (SIM-33)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Movement.Domain;

/// <summary>
///     Something waits for an answer: may it ask in this frame (SIM-33)? At once the first time, then every twentieth
///     frame, and not all of them in the same one.
/// </summary>
internal sealed class AskTurns
{
    internal const int Frames = 20;
    private readonly HashSet<int> _asked = new();

    internal int Waiting => _asked.Count;

    internal bool MayAsk(int who, int frame)
    {
        bool first = _asked.Add(who);
        return RuleLog.Decision("AskTurns.MayAsk", first || (frame + (who & int.MaxValue)) % Frames == 0);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"AskTurns.Clear: {_asked.Count} asked");
        _asked.Clear();
    }
}
