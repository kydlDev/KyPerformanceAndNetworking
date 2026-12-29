// VisitRules.cs - When does a station need a real visit? (SIM-17)

namespace KyPerformanceAndNetworking.Features.Stations.Domain;

/// <summary>
///     When does a station need a real visit (SIM-17)? The game visits each one every second and writes the time into
///     its record, so every idle smelter is sent to every player once a second.
/// </summary>
internal static class VisitRules
{
    /// <summary>Seconds between two visits of a station that has nothing to do.</summary>
    internal const double Idle = 30d;

    /// <summary>Seconds between two visits of a working station with nobody near it.</summary>
    internal const double Far = 10d;

    /// <summary>From here on, in metres, nobody reads the numbers of a station.</summary>
    internal const float Near = 30f;

    /// <summary>Seconds between two visits of a beehive or a sap collector that is not about to be ready.</summary>
    internal const double Slow = 60d;

    /// <summary>Expected outcome: true when the time that passed may wait for a later visit.</summary>
    internal static bool Rests(double since, bool idle, bool far)
    {
        bool soon = (idle && since < Idle) || (far && since < Far);
        return RuleLog.Decision("VisitRules.Rests", soon && since >= 0d);
    }

    /// <summary>
    ///     A beehive or a sap collector: may it wait? Its record says what was there at which time, so nothing is lost
    ///     when it waits, also when another PC goes on.
    /// </summary>
    internal static bool MayWait(double since, double product, double perUnit)
    {
        return RuleLog.Decision("VisitRules.MayWait", since >= 0d && since < Slow && product + since <= perUnit);
    }
}
