// DistantRules.cs - When is a far player only a figure without an object? (CRW-10, CRW-11).

namespace KyPerformanceAndNetworking.Features.Figures.Domain;

/// <summary>
///     When is a far player only a figure without an object (CRW-10)? Everything in the game that counts players around
///     a place looks at most 100 m far (difficulty, drops, shared healing), so nearer ones always have an object
///     (CRW-11).
/// </summary>
internal static class DistantRules
{
    internal const float Counted = 100f;
    internal const float Nearest = 130f;
    private const float Margin = 15f;

    /// <param name="distant">Is he one now?</param>
    /// <param name="metres">How far away he is.</param>
    /// <param name="known">Are his look and all poses there?</param>
    internal static bool IsDistant(bool distant, float metres, bool known)
    {
        return RuleLog.Decision("DistantRules.IsDistant", known && metres > (distant ? Nearest : Nearest + Margin));
    }
}
