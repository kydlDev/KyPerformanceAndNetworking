// AnimationPace.cs - How often a figure is animated, by its rank and distance (CRW-01, CRW-02).

namespace KyPerformanceAndNetworking.Features.Figures.Domain;

/// <summary>How often a figure is animated.</summary>
internal enum Pace
{
    /// <summary>By the engine, as in the game.</summary>
    Full,

    /// <summary>About 20 times a second.</summary>
    Medium,

    /// <summary>About 10 times a second.</summary>
    Low
}

/// <summary>
///     How often a figure is animated, by its rank and distance (CRW-01, CRW-02). The nearest few and everybody who is
///     near stay as they are. Every border has two values, so that nobody goes back and forth between two paces.
/// </summary>
internal static class AnimationPace
{
    /// <summary>So many of the nearest figures always stay as they are.</summary>
    internal const int AlwaysFull = 12;

    private const int MoreFull = 16;
    private const float NearBack = 18f, Near = 22f;
    private const float FarBack = 48f, Far = 55f;
    private const float MediumPause = 0.05f, LowPause = 0.1f;

    /// <param name="now">The pace it has now.</param>
    /// <param name="rank">0 is the nearest figure of all.</param>
    /// <param name="distance">To the camera, in metres.</param>
    internal static Pace Of(Pace now, int rank, float distance)
    {
        bool near = now == Pace.Full ? distance < Near || rank < MoreFull : distance < NearBack || rank < AlwaysFull;
        bool far = now == Pace.Low ? distance > FarBack : distance > Far;
        Pace slow = far ? Pace.Low : Pace.Medium;
        Pace result = near ? Pace.Full : slow;
        return RuleLog.Decision("AnimationPace.Of", result);
    }

    /// <summary>
    ///     Expected outcome: true when it is time for the next step. A slow frame gives one step and not several: only
    ///     the last one would be seen.
    /// </summary>
    internal static bool Due(Pace pace, float waited)
    {
        float pause = pace == Pace.Low ? LowPause : MediumPause;
        return RuleLog.Decision("AnimationPace.Due", pace != Pace.Full && waited >= pause);
    }

    /// <summary>Figures of a herd take their steps in different frames.</summary>
    internal static float Start(int rank)
    {
        const int groups = 5;
        float start = rank % groups * (LowPause / groups);
        RuleLog.Verbose($"AnimationPace.Start: rank {rank} begins with {start:0.000}s");
        return start;
    }
}
