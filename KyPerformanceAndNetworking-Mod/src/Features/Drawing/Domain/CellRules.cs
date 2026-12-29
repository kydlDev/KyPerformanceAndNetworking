// CellRules.cs - When is a block of buildings drawn as one? (REN-02)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     When is a block of buildings drawn as one (REN-02)? After nothing in it has changed for some seconds. A block
///     near the player has the finest models, a far one those the game shows from there. A block is only made again
///     when the player comes nearer than its models are good for: finer ones than needed do no harm.
/// </summary>
internal static class CellRules
{
    private const double JoinShare = 0.25d;

    /// <summary>The side of a block, in metres.</summary>
    internal const float Side = 16f;

    /// <summary>A block is far beyond this distance, unless a test asks for another one.</summary>
    internal const float UsualFar = 30f;

    /// <summary>From here on a block may be made of the models for far away, unless a test asks for more.</summary>
    internal const float UsualCoarse = 80f;

    // a coarse block that is not made again in time gives way to its single pieces here
    private const float CoarseShown = 50f;

    private const float Between = 5f;
    private const float Beside1 = 1f;

    /// <summary>Single pieces for so long after the player pointed at one.</summary>
    internal const double TouchSeconds = 2d;

    internal const double QuietSeconds = 6d;

    internal const double LeastJoinMs = 1d;
    internal const double MostJoinMs = 5d;

    /// <summary>With fewer pieces there is nothing to gain.</summary>
    internal const int LeastPieces = 12;

    /// <summary>Near blocks too, unless a test wants only the far ones.</summary>
    internal static bool NearToo { get; private set; } = true;

    /// <summary>The models for far blocks are used beyond this distance.</summary>
    internal static float Far { get; private set; } = UsualFar;

    /// <summary>The models for blocks far away are used beyond this distance.</summary>
    internal static float Coarse { get; private set; } = UsualCoarse;

    /// <summary>They are not good enough nearer than this.</summary>
    internal static float Near => Far - Between;

    internal static void BeginAt(float far, bool nearToo)
    {
        Far = far;
        NearToo = nearToo;
        Coarse = Math.Max(UsualCoarse, far + CoarseShown);
        RuleLog.Verbose($"CellRules.BeginAt: {far:0}m, near blocks too={nearToo}");
    }

    /// <summary>Which models does a new block at this distance get?</summary>
    internal static BlockDetail DetailFor(float distance)
    {
        BlockDetail result = distance < Coarse ? BlockDetail.Middle : BlockDetail.Coarse;
        return RuleLog.Decision("CellRules.DetailFor", NearToo && distance < Far ? BlockDetail.Fine : result);
    }

    /// <summary>Is the player so near that a block needs finer models than it has?</summary>
    internal static bool NeedsFiner(BlockDetail now, float distance)
    {
        bool fromMiddle = now == BlockDetail.Middle && NearToo && distance < Far;
        bool result = fromMiddle || (now == BlockDetail.Coarse && distance < Coarse - Between);
        return RuleLog.Decision("CellRules.NeedsFiner", result);
    }

    /// <summary>From how far away the models of a block are looked at, at the nearest.</summary>
    internal static float DetailDistance(BlockDetail detail)
    {
        float far = detail == BlockDetail.Coarse ? Coarse - Between : Near;
        return RuleLog.Decision("CellRules.DetailDistance", detail == BlockDetail.Fine ? Beside1 : far);
    }

    internal static (int X, int Y, int Z) CellOf(float x, float y, float z)
    {
        (int X, int Y, int Z) result = ((int)Math.Floor(x / Side), (int)Math.Floor(y / Side),
            (int)Math.Floor(z / Side));
        return RuleLog.Decision("CellRules.CellOf", result);
    }

    /// <summary>The distance from a point to the nearest side of a block; 0 inside.</summary>
    internal static float Distance((int X, int Y, int Z) cell, float x, float y, float z)
    {
        float east = Beside(cell.X, x);
        float up = Beside(cell.Y, y);
        float north = Beside(cell.Z, z);
        float distance = (float)Math.Sqrt(east * east + up * up + north * north);
        if (RuleLog.Due("CellRules.Distance", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CellRules.Distance", RuleLog.DetailSeconds, $"CellRules.Distance: {cell}, returns " +
                                                                       $"{distance:0}m");
        }

        return distance;
    }

    /// <summary>Is the block shown as one model now?</summary>
    /// <param name="detail">Which models is it made of?</param>
    /// <param name="before">Is it shown already?</param>
    /// <param name="distance">Metres to the block.</param>
    internal static bool IsOne(BlockDetail detail, bool before, float distance)
    {
        float from = detail == BlockDetail.Coarse ? CoarseShown : Far;
        return RuleLog.Decision("CellRules.IsOne",
            detail == BlockDetail.Fine || distance > (before ? from - Between : from));
    }

    /// <summary>
    ///     May a block give its memory to another one? Only when that is clearly nearer, so they do not swap.
    /// </summary>
    /// <param name="built">Metres to the block that has a model.</param>
    /// <param name="wanted">Metres to the block that needs one.</param>
    internal static bool GivesWay(float built, float wanted)
    {
        return RuleLog.Decision("CellRules.GivesWay", built > wanted + Side);
    }

    /// <summary>
    ///     How long may a frame work on joining blocks? A quarter of a usual one, between two limits. Before, blocks
    ///     got what time was left: after arriving at a base of 100,000 pieces the frames were late because of the
    ///     single pieces, so nearly nothing was left to join them (2026-12-26).
    /// </summary>
    /// <param name="usualFrameMs">The usual frame of this PC now.</param>
    internal static double JoinMs(double usualFrameMs)
    {
        return RuleLog.Decision("CellRules.JoinM" +
                                "s", Math.Max(LeastJoinMs, Math.Min(MostJoinMs, usualFrameMs * JoinShare)));
    }

    internal static bool MayBuild(int pieces, double quietFor, float distance)
    {
        bool result = pieces >= LeastPieces && quietFor >= QuietSeconds && (NearToo || distance > Far);
        return RuleLog.Decision("CellRules.MayBuild", result);
    }

    /// <summary>Which model of a piece does the game show at this distance? The number of its detail step.</summary>
    /// <param name="size">The size of the piece, in metres.</param>
    /// <param name="distance">How far away it is.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    /// <param name="bias">The game's setting for details.</param>
    /// <param name="steps">From which share of the picture's height each step is used, the finest first.</param>
    internal static int DetailStep(float size, float distance, float tangent, float bias, float[] steps)
    {
        float share = size / (2f * distance * tangent) * bias;
        int step = Array.FindIndex(steps, least => share >= least);
        int result = step < 0 ? steps.Length - 1 : step;
        if (RuleLog.Due("CellRules.DetailStep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CellRules.DetailStep", RuleLog.DetailSeconds, $"CellRules.DetailStep: {size:0.0}m at " +
                                                                         $"{distance:0}m, returns {result} of " +
                                                                         $"{steps.Length}");
        }

        return result;
    }

    private static float Beside(int cell, float at)
    {
        return RuleLog.Decision("CellRules.Beside", Math.Max(0f, Math.Max(cell * Side - at, at - (cell + 1) * Side)));
    }
}
