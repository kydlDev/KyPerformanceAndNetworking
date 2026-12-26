// FlakeSize.cs - A flake in a house is made too small to be seen, and gets its size back outside (REN-28).

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     A flake in a house is made too small to be seen, and gets its size back outside (REN-28). The small size still
///     holds the old one, so nothing has to be remembered for thousands of flakes.
/// </summary>
internal static class FlakeSize
{
    // a power of two, so the size comes back exactly
    private const float Share = 65536f;

    // smaller than any flake of the game, larger than the hidden size of its largest cloud
    private const float Smallest = 0.005f;

    internal static bool IsHidden(float size)
    {
        return RuleLog.Decision("FlakeSize.IsHidden", size < Smallest);
    }

    /// <summary>The size it has in the open, hidden or not.</summary>
    internal static float Real(float size)
    {
        return RuleLog.Decision("FlakeSize.Real", IsHidden(size) ? size * Share : size);
    }

    /// <summary>What its size has to be multiplied with; 1 when it stays as it is.</summary>
    internal static float Factor(float size, bool inHouse)
    {
        float other = inHouse ? 1f / Share : Share;
        return RuleLog.Decision("FlakeSize.Factor", IsHidden(size) == inHouse ? 1f : other);
    }
}
