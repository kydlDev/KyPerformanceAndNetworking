// MistPace.cs - Mist is made by time and not by frames (FIX-28).

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Mist is made by time and not by frames (FIX-28). A source of mist waits until its pause is over and looks once
///     per frame, so more frames mean more mist. Here every source looks 60 times a second, whatever the frame rate is.
/// </summary>
internal sealed class MistPace
{
    internal const float Look = 1f / 60f;

    /// <summary>A slow frame makes up for two looks at most, so that it does not get even slower.</summary>
    internal const int MostPerFrame = 2;

    private int _frame = -1, _looks;
    private double _next;

    /// <summary>Expected outcome: how often every source looks in this frame.</summary>
    internal int Looks(int frame, double now)
    {
        if (frame != _frame)
        {
            _frame = frame;
            int due = now < _next ? 0 : 1 + (int)Math.Min((now - _next) / Look, MostPerFrame);
            _looks = Math.Min(due, MostPerFrame);
            _next = due > MostPerFrame ? now + Look : _next + due * (double)Look;
        }

        return RuleLog.Decision("MistPace.Looks", _looks);
    }

    /// <summary>The game's own rule for one look. True: this source makes one cloud now.</summary>
    internal static bool Ready(ref float timer, float pause)
    {
        timer += Look;
        bool ready = timer > pause;
        timer = ready ? 0f : timer;
        return RuleLog.Decision("MistPace.Ready", ready);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"MistPace.Clear: next look was at {_next:0.0}s");
        _frame = -1;
        _next = 0d;
    }
}
