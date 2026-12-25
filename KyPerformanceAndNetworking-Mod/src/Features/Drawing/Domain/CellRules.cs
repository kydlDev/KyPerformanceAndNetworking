// CellRules.cs - When is a block of buildings drawn as one? (REN-02)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     When is a block of buildings drawn as one (REN-02)? Only from a distance at which nobody can hit, build or look
///     at a single piece, and only after nothing in it has changed for some seconds.
/// </summary>
internal static class CellRules
{
    /// <summary>The side of a block, in metres.</summary>
    internal const float Side = 16f;

    /// <summary>Drawn as one beyond this distance to the block, unless a test asks for another one.</summary>
    internal const float UsualFar = 30f;

    private const float Between = 5f;

    internal const double QuietSeconds = 6d;

    /// <summary>With fewer pieces there is nothing to gain.</summary>
    internal const int LeastPieces = 12;

    /// <summary>Drawn as one beyond this distance to the block.</summary>
    internal static float Far { get; private set; } = UsualFar;

    /// <summary>Single pieces again nearer than this.</summary>
    internal static float Near => Far - Between;

    internal static void BeginAt(float far)
    {
        Far = far;
        RuleLog.Verbose($"CellRules.BeginAt: {far:0}m");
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

    internal static bool IsOne(bool before, float distance)
    {
        return RuleLog.Decision("CellRules.IsOne", distance > (before ? Near : Far));
    }

    internal static bool MayBuild(int pieces, double quietFor, float distance)
    {
        bool result = pieces >= LeastPieces && quietFor >= QuietSeconds && distance > Near;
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
