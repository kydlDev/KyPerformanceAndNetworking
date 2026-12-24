// CalmMoment.cs - Is this a good moment for the automatic save of a host? (SAV-05)

namespace KyPerformanceAndNetworking.Features.Saving.Domain;

/// <summary>Is this a good moment for the automatic save of a host (SAV-05)?</summary>
internal static class CalmMoment
{
    /// <summary>It waits so many seconds at most.</summary>
    internal const double Longest = 180d;

    /// <summary>So long a player must stand still.</summary>
    internal const double StillSeconds = 2d;

    /// <param name="waited">Seconds since the save was due.</param>
    /// <param name="fight">Is there a fight?</param>
    /// <param name="busyHands">Is a menu, the map or the inventory open, or does the player sit or lie?</param>
    /// <param name="stillFor">Seconds without moving.</param>
    internal static bool Saves(double waited, bool fight, bool busyHands, double stillFor)
    {
        bool saves = waited > Longest || (!fight && (busyHands || stillFor > StillSeconds));
        if (RuleLog.Due("CalmMoment.Saves", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CalmMoment.Saves", RuleLog.DetailSeconds, $"CalmMoment.Saves: waited {waited:0}s, " +
                                                                     $"fight={fight}, menu or chair={busyHands}, " +
                                                                     $"still {stillFor:0}s -> {saves}");
        }

        return saves;
    }
}
