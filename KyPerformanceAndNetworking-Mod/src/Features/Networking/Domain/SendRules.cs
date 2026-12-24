// SendRules.cs - How often a player is sent data, how much may be on its way, and which position counts (NET-01 to 03).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>How often a player is sent data, how much may be on its way, and which position counts (NET-01 to
/// 03).</summary>
internal static class SendRules
{
    /// <summary>What the game allows to be on its way to one player, in bytes.</summary>
    internal const int GameWindow = 10240;

    /// <summary>The most this mod allows, in bytes.</summary>
    internal const int LargestWindow = 65536;

    /// <summary>Milliseconds the frames of the server may spend on sending.</summary>
    internal const double FrameBudgetMs = 3d;

    // the rate the game sets for its connections, in bytes per second
    private const double TransportRate = 153600d;
    private const double MsPerSecond = 1000d;

    // a little more than one round trip, so the line never runs dry between two turns
    private const double SpareMs = 60d;

    // more delay than this above the lowest one means that a queue has built up somewhere
    private const int QueueingMs = 100;
    private const float GoodQuality = 0.9f;
    private const int FewPlayers = 10;
    private const double FastInterval = 1d / 20d;
    private const double CrowdInterval = 1d / 15d;
    private const double IdleInterval = 0.1d;

    // farther than this from the reported position the player is being teleported, in metres
    private const float TeleportDistance = 200f;

    /// <summary>Seconds until a player's next turn.</summary>
    /// <param name="players">Connected players.</param>
    /// <param name="sentBytes">What this turn sent.</param>
    /// <param name="uploadShare">Bytes per second this player may use.</param>
    internal static double Interval(int players, int sentBytes, double uploadShare)
    {
        double pace = players <= FewPlayers ? FastInterval : CrowdInterval;
        double wanted = sentBytes <= 0 ? IdleInterval : pace;
        double interval = Math.Max(wanted, sentBytes / Math.Max(1d, uploadShare));
        if (RuleLog.Due("SendRules.Interval", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendRules.Interval", RuleLog.DetailSeconds,
                $"SendRules.Interval: players={players}, sent={sentBytes}B, share={uploadShare:0}B/s -> " +
                $"{interval * MsPerSecond:0}ms");
        }

        return interval;
    }

    /// <summary>
    ///     How many bytes may be on their way to a player: what the line carries in one round trip. Expected outcome:
    ///     never less than the game's own limit, and exactly that on a line that loses data or has a queue.
    /// </summary>
    internal static int Window(int ping, int lowestPing, float quality)
    {
        bool healthy = quality >= GoodQuality && ping - lowestPing <= QueueingMs;
        double carried = TransportRate * (lowestPing + SpareMs) / MsPerSecond;
        int window = healthy ? (int)Math.Min(LargestWindow, Math.Max(GameWindow, carried)) : GameWindow;
        if (RuleLog.Due("SendRules.Window", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendRules.Window", RuleLog.DetailSeconds,
                $"SendRules.Window: ping={ping}ms, lowest={lowestPing}ms, quality={quality:0.00} -> {window}B");
        }

        return window;
    }

    /// <summary>
    ///     Is the character's own position better than the reported one, which is up to two seconds old? Not during a
    ///     teleport, when the two are far apart.
    /// </summary>
    internal static bool UsesLivePosition(bool characterKnown, float metresApart)
    {
        bool live = characterKnown && metresApart <= TeleportDistance;
        if (RuleLog.Due("SendRules.UsesLivePosition", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendRules.UsesLivePosition", RuleLog.DetailSeconds,
                $"SendRules.UsesLivePosition: known={characterKnown}, apart={metresApart:0.0}m -> {live}");
        }

        return live;
    }
}
