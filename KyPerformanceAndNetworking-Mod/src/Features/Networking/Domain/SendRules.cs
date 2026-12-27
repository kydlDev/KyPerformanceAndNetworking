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

    /// <summary>
    ///     The most this mod allows, in bytes: enough for four megabytes per second over a line of 400 ms.
    /// </summary>
    internal const int LargestWindow = 2097152;

    /// <summary>What Steam itself lets wait on one connection, in bytes, unless it is told otherwise.</summary>
    internal const int SteamWindow = 524288;

    /// <summary>What Steam is told to let wait on one connection, in bytes: the largest window twice.</summary>
    internal const int SteamBuffer = 4194304;

    /// <summary>
    ///     What may be on its way to somebody behind a loading screen from the first moment, in bytes: he waits for it,
    ///     and nobody sees a delay there. From the game's ten kilobytes the window took 30 seconds to its full size
    ///     (2026-12-27).
    /// </summary>
    internal const int ArrivalWindow = 102400;

    /// <summary>One packet for him, in bytes: every packet costs a look at all that waits.</summary>
    internal const int ArrivalPacket = 49152;

    /// <summary>Milliseconds the frames of the server may spend on sending.</summary>
    internal const double FrameBudgetMs = 3d;

    /// <summary>
    ///     And while somebody is behind a loading screen: a server has more than 20 of its 33 ms to spare.
    /// </summary>
    internal const double ArrivalBudgetMs = 10d;

    /// <summary>
    ///     On a dedicated server that is not short of time: its own work takes about ten of the 33 ms of a frame.
    /// </summary>
    internal const double RoomyBudgetMs = 20d;

    /// <summary>The fixed speed the game gives every Steam connection, in bytes per second.</summary>
    internal const int GameRate = 153600;

    /// <summary>A line in trouble is not pushed harder than it goes, but gets at least this.</summary>
    internal const int CarefulRate = 65536;

    // a little more than one round trip, so the line never runs dry between two turns
    private const double SpareMs = 60d;
    private const double RateSpare = 1.25d;

    private const double MsPerSecond = 1000d;

    // farther than anything a player gets
    private const float GroundLead = 1000f;

    private const int FewPlayers = 10;
    private const double FastInterval = 1d / 20d;
    private const double CrowdInterval = 1d / 15d;
    private const double SlowestInterval = 0.2d;
    private const double IdleGrowth = 1.5d;
    private const double TightFrames = 1.5d;

    // more than this in one pass means that more was waiting
    private const int FullPass = 8000;
    private const int MostPasses = 16;

    // one turn never takes more of a player's upload than for this long
    private const double TurnSeconds = 0.25d;

    // farther than this from the reported position the player is being teleported, in metres
    private const float TeleportDistance = 200f;

    /// <summary>Milliseconds a frame may spend on sending.</summary>
    /// <param name="arriving">Is somebody behind a loading screen?</param>
    /// <param name="much">Or does somebody wait for much more than one turn can take?</param>
    /// <param name="roomy">Is it a dedicated server whose frames are not late?</param>
    internal static double Budget(bool arriving, bool much, bool roomy)
    {
        double more = arriving && roomy ? RoomyBudgetMs : ArrivalBudgetMs;
        return RuleLog.Decision("SendRules.Budget", arriving || much ? more : FrameBudgetMs);
    }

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
    ///     Full is told by the size before packing: packed ones were always small, so a base of 100,000 pieces took a
    ///     minute on a line that could carry many times as much (2026-12-27).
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
    ///     So many metres earlier a record goes. What a player did to the ground is one record in the middle of its
    ///     zone: it went out after thousands of walls that were nearer, and until then the old hill with its grass
    ///     stood over the floors of the base (user, 2026-12-27).
    /// </summary>
    /// <param name="ground">Is it the changed ground of a zone?</param>
    /// <param name="known">Does the player have it already, so that it is only a change?</param>
    internal static float Lead(bool ground, bool known)
    {
        return RuleLog.Decision("SendRules.Lead", ground && !known ? GroundLead : 0f);
    }

    /// <summary>
    ///     Did a pass end because the room was used up, so that more is waiting? One record more may have fitted.
    /// </summary>
    /// <param name="waiting">Bytes on their way before the pass, as the game was told.</param>
    /// <param name="records">The size of the records of the pass before packing.</param>
    internal static bool UsedItsRoom(int waiting, int records)
    {
        // below zero: a larger packet than the game's own is allowed. The list for one packet can end before it is
        // full, so as much as the game sends means that more may wait: one turn sent one packet only (2026-12-27)
        int room = GameWindow - waiting;
        return RuleLog.Decision("SendRules.UsedItsRoom",
            room < LeastRoom || records >= Math.Min(room, GameWindow));
    }

    /// <summary>
    ///     Is so much on its way already that the game sends nothing? Then another pass in this turn would only look at
    ///     everything again for nothing.
    /// </summary>
    internal static bool HasNoRoom(int waiting)
    {
        return RuleLog.Decision("SendRules.HasNoRoom", GameWindow - waiting < LeastRoom);
    }

    /// <summary>
    ///     How fast the line may send, in bytes per second. A healthy line may always go a quarter faster than it does,
    ///     so it finds its own limit. Expected outcome: never less than the game's fixed speed, except on a line in
    ///     trouble, and never much more than the player's share of the upload.
    /// </summary>
    /// <param name="window">Bytes that may be on their way.</param>
    /// <param name="lowestPing">The lowest delay of the line, in milliseconds.</param>
    /// <param name="sending">Bytes per second that go out now.</param>
    /// <param name="trouble">Does data wait or get lost?</param>
    /// <param name="uploadShare">Bytes per second this player may use.</param>
    internal static int Rate(int window, int lowestPing, double sending, bool trouble, double uploadShare)
    {
        double needed = Math.Max(window * MsPerSecond / (lowestPing + SpareMs), sending) * RateSpare;
        double most = Math.Max(GameRate, uploadShare * RateSpare);
        double healthy = Math.Max(GameRate, Math.Min(needed, most));
        double careful = Math.Max(CarefulRate, Math.Min(sending, most));
        int rate = (int)(trouble ? careful : healthy);
        if (RuleLog.Due("SendRules.Rate", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendRules.Rate", RuleLog.DetailSeconds,
                $"SendRules.Rate: window={window}B, lowest={lowestPing}ms, sending={sending:0}B/s, trouble={trouble} " +
                $"-> {rate}B/s");
        }

        return rate;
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
