// SendRules.cs - How often and how fast a player is sent data, and which position counts (NET-01 to 04).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>How often and how fast a player is sent data, and which position counts (NET-01 to 04).</summary>
internal static class SendRules
{
    /// <summary>What the game allows to be on its way to one player, in bytes.</summary>
    internal const int GameWindow = 10240;

    /// <summary>The game sends nothing when less than this is free, in bytes.</summary>
    internal const int LeastRoom = 2048;

    /// <summary>The most this mod allows, in bytes.</summary>
    internal const int LargestWindow = 524288;

    /// <summary>Milliseconds the frames of the server may spend on sending.</summary>
    internal const double FrameBudgetMs = 3d;

    /// <summary>The fixed speed the game gives every Steam connection, in bytes per second.</summary>
    internal const int GameRate = 153600;

    private const double MsPerSecond = 1000d;

    private const int FewPlayers = 10;
    private const double FastInterval = 1d / 20d;
    private const double CrowdInterval = 1d / 15d;
    private const double SlowestInterval = 0.2d;
    private const double IdleGrowth = 1.5d;
    private const double TightFrames = 1.5d;

    // more than this in one pass means that more was waiting
    private const int FullPass = 8000;
    private const int MostPasses = 8;

    // one turn never takes more of a player's upload than for this long
    private const double TurnSeconds = 0.25d;

    // farther than this from the reported position the player is being teleported, in metres
    private const float TeleportDistance = 200f;

    /// <summary>Seconds until a player's next turn.</summary>
    /// <param name="players">Connected players.</param>
    /// <param name="sentBytes">What this turn sent.</param>
    /// <param name="uploadShare">Bytes per second this player may use.</param>
    /// <param name="idleTurns">Turns in a row that had nothing for him.</param>
    /// <param name="tight">Do the frames of this PC take longer than usual?</param>
    internal static double Interval(int players, int sentBytes, double uploadShare, int idleTurns, bool tight)
    {
        double pace = (players <= FewPlayers ? FastInterval : CrowdInterval) * (tight ? TightFrames : 1d);
        double wanted = Math.Min(Math.Max(pace, SlowestInterval), pace * Math.Pow(IdleGrowth, idleTurns));
        double interval = Math.Max(wanted, sentBytes / Math.Max(1d, uploadShare));
        if (RuleLog.Due("SendRules.Interval", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendRules.Interval", RuleLog.DetailSeconds,
                $"SendRules.Interval: players={players}, sent={sentBytes}B, share={uploadShare:0}B/s, " +
                $"idle={idleTurns}, tight={tight} -> {interval * MsPerSecond:0}ms");
        }

        return interval;
    }

    /// <summary>
    ///     May the same player be sent another pass in this frame? One pass is never larger than the game's own packet,
    ///     so a fast line needs several. Expected outcome: no when the last pass was not full, or his share is used up.
    /// </summary>
    internal static bool MaySendMore(int passes, int lastPass, int turnBytes, double uploadShare)
    {
        bool more = passes < MostPasses && lastPass >= FullPass && turnBytes < uploadShare * TurnSeconds;
        if (RuleLog.Due("SendRules.MaySendMore", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendRules.MaySendMore", RuleLog.DetailSeconds,
                $"SendRules.MaySendMore: passes={passes}, last={lastPass}B, turn={turnBytes}B, returns {more}");
        }

        return more;
    }

    /// <summary>
    ///     How long new data waits before it leaves this PC, in milliseconds. The game counts what waits and what is on
    ///     its way together, so what the line holds in one round trip is taken off.
    /// </summary>
    internal static double QueueMs(int waiting, int ping) => Math.Max(0d, waiting * MsPerSecond / GameRate - ping);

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
