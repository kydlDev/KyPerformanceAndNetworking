// SmokeShare.cs - Which puffs of smoke are drawn? (REN-26)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>Which puffs of smoke are drawn (REN-26)? An even share of them, one after the other.</summary>
internal static class SmokeShare
{
    private const long Whole = 100L;

    /// <summary>Expected outcome: of every hundred puffs as many as the percentage, evenly spread.</summary>
    /// <param name="number">The number of the puff, counted from the first one.</param>
    /// <param name="percent">How many of a hundred are drawn.</param>
    internal static bool IsDrawn(long number, int percent)
    {
        bool result = (number + 1L) * percent / Whole > number * percent / Whole;
        return RuleLog.Decision("SmokeShare.IsDrawn", result);
    }
}
