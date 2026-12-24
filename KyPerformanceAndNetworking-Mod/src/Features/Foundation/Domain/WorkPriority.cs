// WorkPriority.cs - How early a kind of work gets its part of the frame's spare time (FND-02).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>How early a kind of work gets its part of the frame's spare time (FND-02).</summary>
internal enum WorkPriority
{
    /// <summary>Objects near the player.</summary>
    High,

    /// <summary>Checks with a deadline, for example the wear of buildings.</summary>
    Medium,

    /// <summary>Work that may wait, for example removing what is out of reach.</summary>
    Low
}
