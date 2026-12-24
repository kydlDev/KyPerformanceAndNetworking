// FeatureState.cs - The states a performance or networking feature can be in (FND-04).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>The states a performance or networking feature can be in (FND-04).</summary>
internal enum FeatureState
{
    /// <summary>Switched off: nothing is attached to the game.</summary>
    Off = 0,

    /// <summary>Its patches are being attached.</summary>
    Starting = 1,

    /// <summary>Attached and working.</summary>
    On = 2,

    /// <summary>Attached, and the game's own way runs beside ours to compare the results (FND-06).</summary>
    Checking = 3,

    /// <summary>Not attached in this world, because another mod does the same job (FND-05).</summary>
    StoodDown = 4,

    /// <summary>Not attached until the game is started again, because something went wrong.</summary>
    Failed = 5
}
