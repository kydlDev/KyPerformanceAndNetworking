// Likeness.cs - Is a joined model still the same as its pieces? (REN-21)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>Is a joined model still the same as its pieces (REN-21)?</summary>
internal enum Likeness
{
    /// <summary>Not all pieces were compared yet.</summary>
    Open,
    Same,
    Different
}
