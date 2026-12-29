// CopyRules.cs - Which equal parts of a block are drawn as copies instead of joined into its model (REN-22).

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>Which equal parts of a block are drawn as copies instead of joined into its model (REN-22).</summary>
internal static class CopyRules
{
    /// <summary>The engine draws at most so many in one order.</summary>
    internal const int MostInOneOrder = 511;

    // about what one point of a joined model takes on the graphics card
    private const int PointBytes = 36;
    private const int LeastCopies = 4;

    // an order costs time in every frame, so it has to save this much memory
    private const long LeastSaved = 128L * 1024L;

    /// <param name="points">Points of the model.</param>
    /// <param name="copies">How often it stands in the block.</param>
    internal static bool IsWorthIt(int points, int copies)
    {
        long saved = (long)points * PointBytes * (copies - 1);
        return RuleLog.Decision("CopyRules.IsWorthIt", copies >= LeastCopies && saved >= LeastSaved);
    }

    /// <summary>How many of them the next order draws.</summary>
    internal static int InOrder(int copies, int drawn)
    {
        int left = copies - drawn;
        return RuleLog.Decision("CopyRules.InOrder", left > MostInOneOrder ? MostInOneOrder : left);
    }
}
