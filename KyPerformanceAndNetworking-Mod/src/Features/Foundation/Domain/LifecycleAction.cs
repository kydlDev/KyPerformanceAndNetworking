// LifecycleAction.cs - What has to be done to the game when a feature changes its state (FND-04).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>What has to be done to the game when a feature changes its state (FND-04).</summary>
internal enum LifecycleAction
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>Attach every patch of the feature.</summary>
    Attach = 1,

    /// <summary>Remove every patch and restore what the feature hid or changed.</summary>
    Detach = 2,

    /// <summary>Forget everything about the world that was left; the patches stay.</summary>
    ClearWorld = 3
}
