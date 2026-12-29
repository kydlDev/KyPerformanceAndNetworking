// ReceiveShare.cs - How much of a frame may be spent on messages that came in (NET-20).

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     How much of a frame may be spent on messages that came in (NET-20). What is left waits in its order for the next
///     frame, and at least one message of every player is read in each frame.
/// </summary>
internal static class ReceiveShare
{
    internal const double UsualMs = 6d;

    // so many waiting frames in a row, and everything is read
    internal const int MostFrames = 20;

    internal static bool MayRead(double spentMs, int readNow, int framesWaited, bool loading)
    {
        bool may = loading || readNow == 0 || framesWaited >= MostFrames || spentMs < UsualMs;
        return RuleLog.Decision("ReceiveShare.MayRead", may);
    }
}
