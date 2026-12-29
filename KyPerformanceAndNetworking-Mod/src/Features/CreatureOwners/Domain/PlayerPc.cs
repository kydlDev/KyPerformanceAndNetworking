// PlayerPc.cs - One player's PC as the choice of an owner sees it (OWN-01).

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>One player's PC as the choice of an owner sees it (OWN-01).</summary>
internal readonly record struct PlayerPc
{
    /// <param name="id">The player.</param>
    /// <param name="delay">The lowest delay to the server and back, in milliseconds.</param>
    /// <param name="penalty">What his PC's frames cost, in milliseconds, see <see cref="PcHealth" />.</param>
    /// <param name="silent">Has nothing come from him for some seconds?</param>
    /// <param name="runs">How many creatures he takes care of.</param>
    /// <param name="distance">How far he is from the creature, in metres.</param>
    /// <param name="canRun">Is the creature in his area, and does he have it already?</param>
    internal PlayerPc(long id, double delay, double penalty, bool silent, int runs, double distance, bool canRun)
    {
        (Id, Delay, Penalty, Silent, Runs, Distance, CanRun) = (id, delay, penalty, silent, runs, distance, canRun);

        if (RuleLog.Due("PlayerPc.PlayerPc", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayerPc.PlayerPc", RuleLog.DetailSeconds, $"PlayerPc.PlayerPc: {id}, " +
                                                                      $"delay={delay:0.000}, penalty={penalty:0.0}, " +
                                                                      $"silent={silent}, runs={runs}, {distance:0}m, " +
                                                                      $"may run={canRun}");
        }
    }

    internal long Id { get; }

    internal double Delay { get; }

    internal double Penalty { get; }

    internal bool Silent { get; }

    internal int Runs { get; }

    internal double Distance { get; }

    internal bool CanRun { get; }
}
