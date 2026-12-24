// SlowBurnStep.cs - What to do with the fuel of a fire after a look at it (NET-07).

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>What to do with the fuel of a fire after a look at it (NET-07).</summary>
internal enum SlowBurnStep
{
    /// <summary>Nothing: it is stored later.</summary>
    Wait,

    /// <summary>The game stores it now.</summary>
    Store,

    /// <summary>First the time until the look before is counted, then the game stores the rest.</summary>
    Settle
}
