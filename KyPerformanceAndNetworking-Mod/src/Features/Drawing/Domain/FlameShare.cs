// FlameShare.cs - Which far flames show the picture of another flame of their kind? (REN-14)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Which far flames show the picture of another flame of their kind (REN-14)? A few of them run as in the game, the
///     others show what these do. With eight of them no two neighbours burn alike.
/// </summary>
internal static class FlameShare
{
    /// <summary>So many flames of a kind run by themselves.</summary>
    internal const int Leaders = 8;

    /// <summary>With fewer flames of a kind than this it is not worth it.</summary>
    internal const int Least = 24;

    /// <summary>Nearer than this every flame is its own.</summary>
    internal const float Near = 12f;

    // so that a flame does not change from one to the other while the player stands at the border
    private const float Border = 2f;

    /// <summary>Is the flame far enough away?</summary>
    /// <param name="shares">Does it show the picture of another one already?</param>
    /// <param name="distance">Metres from the eye.</param>
    internal static bool IsFar(bool shares, float distance)
    {
        return RuleLog.Decision("FlameShare.IsFar", distance > (shares ? Near : Near + Border));
    }

    /// <summary>Whose picture does this flame show? Expected outcome: -1 when it runs by itself.</summary>
    /// <param name="place">Its place among the far flames of its kind.</param>
    /// <param name="count">How many far flames of its kind there are.</param>
    internal static int LeaderOf(int place, int count)
    {
        int result = count < Least || place < Leaders ? -1 : place % Leaders;
        return RuleLog.Decision("FlameShare.LeaderOf", result);
    }
}
