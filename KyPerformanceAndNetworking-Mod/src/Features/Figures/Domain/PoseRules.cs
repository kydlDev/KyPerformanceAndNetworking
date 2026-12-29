// PoseRules.cs - Which ready pose a far figure shows (CRW-03).

using System;

namespace KyPerformanceAndNetworking.Features.Figures.Domain;

/// <summary>What a far figure does.</summary>
internal enum Gait
{
    /// <summary>It stands.</summary>
    Stands,

    /// <summary>It walks.</summary>
    Walks,

    /// <summary>It runs.</summary>
    Runs
}

/// <summary>Which ready pose a far figure shows (CRW-03): one of 16 for standing, walking and running.</summary>
internal static class PoseRules
{
    internal const int Poses = 16;

    /// <summary>Nearer figures are always the game's.</summary>
    internal const float Nearest = 45f;

    private const float Margin = 5f;
    private const float Still = 0.2f;
    private const float Walk = 2.5f;

    internal static Gait Of(float metresPerSecond)
    {
        Gait moving = metresPerSecond < Walk ? Gait.Walks : Gait.Runs;
        return RuleLog.Decision("PoseRules.Of", metresPerSecond < Still ? Gait.Stands : moving);
    }

    /// <summary>The pose at this part of the movement; a movement begins again after 1.</summary>
    internal static int At(double phase)
    {
        double part = phase - Math.Floor(phase);
        return RuleLog.Decision("PoseRules.At", Math.Min(Poses - 1, (int)(part * Poses)));
    }

    /// <summary>It does not change its kind back and forth at the border.</summary>
    internal static bool IsFar(bool drawn, float metres)
    {
        return RuleLog.Decision("PoseRules.IsFar", metres > (drawn ? Nearest : Nearest + Margin));
    }
}
