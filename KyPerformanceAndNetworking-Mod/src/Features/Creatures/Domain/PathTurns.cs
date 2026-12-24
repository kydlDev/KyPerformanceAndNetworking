// PathTurns.cs - How many creatures may look for a new way in one frame? (SIM-11)

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Creatures.Domain;

/// <summary>
///     How many creatures may look for a new way in one frame (SIM-11)? When a whole herd changes its goal, all of them
///     ask in the same frame. After the first few, one that has a way already goes on with it for a moment.
/// </summary>
internal sealed class PathTurns
{
    /// <summary>New ways per frame.</summary>
    internal const int Most = 4;

    /// <summary>Nobody goes on longer than this with an old way, in seconds.</summary>
    internal const double LongestWait = 1d;

    // the game's own rules: a new way after a second when the goal moved, after five in any case
    private const double AfterMove = 1d;
    private const double InAnyCase = 5d;
    private const float GoalMoved = 1f;
    private int _frame = -1;
    private int _made;

    /// <summary>Expected outcome: true when the creature keeps its way for now and asks again next time.</summary>
    /// <param name="frame">The number of this frame.</param>
    /// <param name="boss">A boss never waits.</param>
    /// <param name="hasWay">Does it have a way that it can go on with?</param>
    /// <param name="since">Seconds since its last way.</param>
    /// <param name="goalMoved">How far its goal is from that of the last way, in metres.</param>
    internal bool Waits(int frame, bool boss, bool hasWay, double since, float goalMoved)
    {
        _made = frame == _frame ? _made : 0;
        _frame = frame;
        double due = goalMoved >= GoalMoved ? AfterMove : InAnyCase;
        bool wants = since >= due;
        bool waits = wants && !boss && hasWay && _made >= Most && since < due + LongestWait;
        _made += wants && !waits ? 1 : 0;
        if (RuleLog.Due("PathTurns.Waits", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathTurns.Waits", RuleLog.DetailSeconds,
                $"PathTurns.Waits: wants={wants}, boss={boss}, way={hasWay}, made={_made}, returns {waits}");
        }

        return waits;
    }
}
