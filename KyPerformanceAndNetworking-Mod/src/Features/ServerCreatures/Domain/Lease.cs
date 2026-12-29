// Lease.cs - For how long the word of the server counts (OWN-17).

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

/// <summary>
///     For how long the word of the server counts (OWN-17): three times as long as until its next message.
/// </summary>
internal sealed class Lease
{
    internal const double EverySeconds = 5d;
    internal const double Seconds = 3d * EverySeconds;
    private double _until = double.MinValue;

    /// <summary>The server runs creatures, or it stopped.</summary>
    internal void Heard(bool runs, double now)
    {
        _until = runs ? now + Seconds : double.MinValue;
        RuleLog.Decision("Lease.Heard", runs);
    }

    internal bool Counts(double now)
    {
        return RuleLog.Decision("Lease.Counts", now < _until);
    }
}
