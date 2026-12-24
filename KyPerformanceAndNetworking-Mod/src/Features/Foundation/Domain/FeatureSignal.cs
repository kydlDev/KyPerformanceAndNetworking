// FeatureSignal.cs - What can happen to a feature, as seen by its life cycle (FND-04).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>What can happen to a feature, as seen by its life cycle (FND-04).</summary>
internal enum FeatureSignal
{
    /// <summary>The settings ask for the feature.</summary>
    SwitchedOn = 0,

    /// <summary>The settings no longer ask for the feature.</summary>
    SwitchedOff = 1,

    /// <summary>Every patch of the feature is attached.</summary>
    Attached = 2,

    /// <summary>At least one patch could not be attached.</summary>
    AttachFailed = 3,

    /// <summary>Another mod does the same job.</summary>
    ConflictFound = 4,

    /// <summary>Compare with the game's own way from now on.</summary>
    CheckStarted = 5,

    /// <summary>Stop comparing.</summary>
    CheckEnded = 6,

    /// <summary>The comparison found a different result.</summary>
    DifferenceFound = 7,

    /// <summary>The feature threw an unexpected error.</summary>
    ErrorThrown = 8,

    /// <summary>The player left the world.</summary>
    WorldClosed = 9
}
