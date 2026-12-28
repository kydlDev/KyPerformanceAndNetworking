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

    /// <summary>So long nothing new came, and everything stands there: the block is real now.</summary>
    internal const double Settled = 1d;

    /// <summary>So long after a change of a mesh block its mesh is made again.</summary>
    internal const double Again = 2d;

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

    /// <summary>
    ///     Mesh or objects? A mesh block becomes real as soon as somebody needs it, and only then; it is real when the
    ///     last of its pieces stands there.
    /// </summary>
    /// <param name="now">What it is.</param>
    /// <param name="needed">Is the player near, or somebody who stands on something or can break it?</param>
    /// <param name="missing">So many of its pieces are no objects yet.</param>
    /// <param name="quietFor">Seconds since the last new record.</param>
    internal static BlockState Next(BlockState now, bool needed, int missing, double quietFor)
    {
        BlockState next = now;
        if (now == BlockState.Held && needed)
        {
            next = BlockState.Coming;
        }
        else if (now == BlockState.Coming && missing == 0 && quietFor >= Settled)
        {
            next = BlockState.Real;
        }
        else
        {
            // it stays what it is
        }

        return RuleLog.Decision("RecordRules.Next", next);
    }

    /// <summary>
    ///     Is a mesh not worth it? Then the few pieces of a mesh block become objects, or nobody would see them.
    /// </summary>
    internal static bool IsTooSmall(int missing, double quietFor)
    {
        return RuleLog.Decision("RecordRules.IsTooSmall",
            missing > 0 && missing < CellRules.LeastPieces && quietFor >= Again);
    }

    /// <summary>Is the mesh of a mesh block old? It is all there is to see, so every change counts.</summary>
    internal static bool IsOld(bool changed, bool coarse, double quietFor)
    {
        return RuleLog.Decision("RecordRules.IsOld", coarse || (changed && quietFor >= Again));
    }
}
