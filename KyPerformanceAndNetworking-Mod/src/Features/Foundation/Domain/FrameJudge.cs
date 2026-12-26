// FrameJudge.cs - Which part of the PC sets the frame rate? One vote per frame, one answer per second (FND-09).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Which part of the PC sets the frame rate (FND-09)? Every frame gives one vote, every second gives one result,
///     and the answer changes after the same result three times, so it does not jump.
/// </summary>
internal sealed class FrameJudge
{
    internal const double RoundSeconds = 1d;
    internal const int EqualRounds = 3;

    // the longest part must fill so much of the frame, otherwise the frame waited for the screen or a limit
    private const double Fills = 0.85d;

    // a collection that stops the game for so long is the reason for the frame
    private const double LongFrame = 2d;

    private readonly Dictionary<FrameLimit, int> _votes = new();
    private int _equal;
    private FrameLimit _last;
    private double _roundEnds;

    internal FrameLimit Answer { get; private set; }

    /// <summary>The vote of one frame.</summary>
    /// <param name="frameMs">The whole frame.</param>
    /// <param name="mainMs">The main thread at work, without waiting for the picture.</param>
    /// <param name="renderMs">The render thread at work.</param>
    /// <param name="cardMs">The graphics card at work.</param>
    internal static FrameLimit Vote(double frameMs, double mainMs, double renderMs, double cardMs)
    {
        FrameLimit longest = FrameLimit.MainThread;
        double most = mainMs;
        if (renderMs > most)
        {
            longest = FrameLimit.RenderThread;
            most = renderMs;
        }

        if (cardMs > most)
        {
            longest = FrameLimit.GraphicsCard;
            most = cardMs;
        }

        FrameLimit held = most < frameMs * Fills ? FrameLimit.FrameCap : longest;
        FrameLimit vote = most <= 0d ? FrameLimit.Unknown : held;
        if (RuleLog.Due("FrameJudge.Vote", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameJudge.Vote", RuleLog.DetailSeconds, $"FrameJudge.Vote: frame {frameMs:0.0}, main " +
                                                                    $"{mainMs:0.0}, render {renderMs:0.0}, card " +
                                                                    $"{cardMs:0.0} ms, returns {vote}");
        }

        return vote;
    }

    /// <summary>The vote when only the work of the main thread is known.</summary>
    /// <param name="share">The share of the time in which it worked; below 0 when nobody knows.</param>
    internal static FrameLimit FromShare(double share)
    {
        FrameLimit known = share >= Fills ? FrameLimit.MainThread : FrameLimit.Picture;
        return RuleLog.Decision("FrameJudge.FromShare", share < 0d ? FrameLimit.Unknown : known);
    }

    /// <summary>A frame has ended. Expected outcome: the answer after it.</summary>
    /// <param name="now">Seconds.</param>
    /// <param name="vote">See <see cref="Vote" />.</param>
    /// <param name="collected">Was memory collected in this frame?</param>
    /// <param name="times">How many times as long as usual was the frame?</param>
    internal FrameLimit Add(double now, FrameLimit vote, bool collected, double times)
    {
        FrameLimit counted = collected && times > LongFrame ? FrameLimit.GarbageCollection : vote;
        _votes[counted] = _votes.TryGetValue(counted, out int before) ? before + 1 : 1;
        if (now >= _roundEnds)
        {
            FrameLimit result = _votes.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).First().Key;
            _equal = result == _last ? _equal + 1 : 1;
            _last = result;
            Answer = _equal >= EqualRounds ? result : Answer;
            _votes.Clear();
            _roundEnds = now + RoundSeconds;
        }

        if (RuleLog.Due("FrameJudge.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameJudge.Add", RuleLog.DetailSeconds, $"FrameJudge.Add: {counted}, returns {Answer}");
        }

        return Answer;
    }
}
