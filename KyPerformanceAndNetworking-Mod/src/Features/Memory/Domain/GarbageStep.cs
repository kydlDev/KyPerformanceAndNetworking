// GarbageStep.cs - What happens with the garbage of the program in this frame (SAV-12).

namespace KyPerformanceAndNetworking.Features.Memory.Domain;

/// <summary>What happens with the garbage of the program in this frame (SAV-12).</summary>
internal enum GarbageStep
{
    /// <summary>As the game does it.</summary>
    Usual,

    /// <summary>It waits.</summary>
    Hold,

    /// <summary>All of it, now.</summary>
    Full,

    /// <summary>A small part of what was held back.</summary>
    Part
}
