// SaveLead.cs - When does the preparation of the next world save begin, and how much of it goes into a frame? (SAV-02)

using System;

namespace KyPerformanceAndNetworking.Features.Saving.Domain;

/// <summary>
///     When does the preparation of the next world save begin, and how much of it goes into a frame (SAV-02)?
/// </summary>
internal static class SaveLead
{
    /// <summary>So many seconds before the save it begins.</summary>
    internal const double Seconds = 20d;

    /// <summary>The usual share of a frame, in milliseconds.</summary>
    internal const double FrameMs = 1d;

    /// <summary>The largest share of a frame, for very large worlds.</summary>
    internal const double MostMs = 3d;

    // what was copied early changes most often until the save, so it ends shortly before it
    private const double Spare = 2d;

    /// <param name="left">Seconds until the automatic save.</param>
    internal static bool Begins(double left)
    {
        return RuleLog.Decision("SaveLead.Begins", left > 0d && left <= Seconds);
    }

    /// <summary>Milliseconds for this frame. Expected outcome: more only when it would not be done in time.</summary>
    /// <param name="waiting">Objects that are not copied yet.</param>
    /// <param name="perMs">Objects copied in a millisecond so far.</param>
    /// <param name="left">Seconds until the save.</param>
    /// <param name="frame">Seconds of a frame.</param>
    internal static double Share(int waiting, double perMs, double left, double frame)
    {
        double frames = Math.Max(1d, (left - Spare) / Math.Max(0.001d, frame));
        double needed = waiting / Math.Max(1d, perMs) / frames;
        return RuleLog.Decision("SaveLead.Share", Math.Max(FrameMs, Math.Min(MostMs, needed)));
    }
}
