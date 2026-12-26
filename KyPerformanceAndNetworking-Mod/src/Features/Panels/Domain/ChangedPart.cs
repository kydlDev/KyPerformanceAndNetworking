// ChangedPart.cs - Which part of a picture changed since it was sent last? (REN-30)

using System;

namespace KyPerformanceAndNetworking.Features.Panels.Domain;

/// <summary>Which part of a picture changed since it was sent last (REN-30)?</summary>
internal sealed class ChangedPart
{
    // more than a quarter of the picture: then all of it goes in one piece
    private const int Share = 4;
    private int _right = int.MinValue;
    private int _top = int.MinValue;

    internal int Left { get; private set; } = int.MaxValue;

    internal int Bottom { get; private set; } = int.MaxValue;

    internal int Wide => IsEmpty ? 0 : _right - Left + 1;

    internal int High => IsEmpty ? 0 : _top - Bottom + 1;

    private bool IsEmpty => _right < Left;

    internal void Add(int x, int y)
    {
        Left = Math.Min(Left, x);
        Bottom = Math.Min(Bottom, y);
        _right = Math.Max(_right, x);
        _top = Math.Max(_top, y);
        if (RuleLog.Due("ChangedPart.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedPart.Add", RuleLog.DetailSeconds, $"ChangedPart.Add: {x}/{y}, now {Wide}x{High}");
        }
    }

    /// <summary>Expected outcome: false when nothing is known or most of the picture changed.</summary>
    internal bool Pays(int width, int height)
    {
        return RuleLog.Decision("ChangedPart.Pays", !IsEmpty && (long)Wide * High * Share <= (long)width * height);
    }

    internal void Clear()
    {
        if (RuleLog.Due("ChangedPart.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedPart.Clear", RuleLog.DetailSeconds, $"ChangedPart.Clear: {Wide}x{High}");
        }

        Left = int.MaxValue;
        Bottom = int.MaxValue;
        _right = int.MinValue;
        _top = int.MinValue;
    }
}
