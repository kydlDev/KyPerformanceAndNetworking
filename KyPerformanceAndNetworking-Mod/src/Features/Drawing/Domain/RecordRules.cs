// RecordRules.cs - When is a far block drawn from the records of its pieces? (REN-36)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     When is a far block drawn from the records of its pieces (REN-36)? As soon as enough of them are known and none
///     came for half a second. Near the player the real pieces stand sooner than a block is joined.
/// </summary>
internal static class RecordRules
{
    /// <summary>Nearer blocks wait for the real pieces, in metres.</summary>
    internal const float Nearest = 40f;

    /// <summary>Seconds without a new record.</summary>
    internal const double Quiet = 0.5d;

    // a block is made again when at least this share of it is new
    private const float WorthIt = 0.25f;

    /// <summary>Expected outcome: true when a model of the block is worth its work now.</summary>
    /// <param name="missing">Known pieces that do not stand there yet.</param>
    /// <param name="shown">So many of them are in the model that is shown; 0 without one.</param>
    /// <param name="quietFor">Seconds since the last new record.</param>
    /// <param name="metres">How far away the block is.</param>
    internal static bool IsDue(int missing, int shown, double quietFor, float metres)
    {
        bool worth = missing >= CellRules.LeastPieces && missing - shown >= missing * WorthIt;
        return RuleLog.Decision("RecordRules.IsDue", worth && quietFor >= Quiet && metres >= Nearest);
    }
}
